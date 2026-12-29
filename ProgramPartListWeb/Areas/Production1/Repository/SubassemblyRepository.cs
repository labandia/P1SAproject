using Dapper;
using DocumentFormat.OpenXml.Bibliography;
using ProgramPartListWeb.Areas.Production1.Interface;
using ProgramPartListWeb.Areas.Production1.Model;
using ProgramPartListWeb.Utilities.DataAccess;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace ProgramPartListWeb.Areas.Production1.Repository
{
    public class SubassemblyRepository : ISubassemblyRepository
    {
        public class ProductionSectionConfig
        {
            public string SectionName { get; set; }
            public string TableName { get; set; }
            public string[] Columns { get; set; }        // writable columns, GroupDate first
            public string[] GroupColumns { get; set; }   // columns that make up the section output
            public string[] DisplayNames { get; set; }   // label for each GroupColumn
            public string TargetTable { get; set; }      // table holding targets per GroupName
        }

        private static readonly Dictionary<int, ProductionSectionConfig> SectionConfig =
            new Dictionary<int, ProductionSectionConfig>
            {
            {
                1, new ProductionSectionConfig
                {
                    SectionName = "Molding",
                    TableName = "ProductionP1_Molding",
                    Columns = new[]
                    {
                        "GroupDate", "MoldFrame", "MoldImpeller",
                        "MoldInsulator", "ServoMotor", "TargetOutput"
                    },
                    GroupColumns = new[]
                    {
                        "MoldFrame", "MoldImpeller", "MoldInsulator", "ServoMotor"
                    },
                    DisplayNames = new[]
                    {
                        "MOLD FRAME", "MOLD IMPELLER", "MOLD INSULATOR", "SERVO MOTOR"
                    },
                    TargetTable = "ProductionP1_Molding"
                }
            },
            {
                2, new ProductionSectionConfig
                {
                    SectionName = "Press",
                    TableName = "ProductionP1_Press",
                    Columns = new[] { "GroupDate", "RotorCover", "Aluminum", "Stator", "ServoMotor" },
                    GroupColumns = new[] { "RotorCover", "Aluminum", "Stator", "ServoMotor" },
                    DisplayNames = new[] { "ROTOR COVER", "ALUMINUM FRAME", "STATOR", "SERVO MOTOR" },
                    TargetTable = "ProductionP1_Press"
                }
            },
            {
                3, new ProductionSectionConfig
                {
                    SectionName = "Rotor",
                    TableName = "ProductionP1_Rotor",
                    Columns = new[] { "GroupDate", "Group1", "Group2", "Group3", "OP" },
                    GroupColumns = new[] { "Group1", "Group2", "Group3", "OP" },
                    DisplayNames = new[] { "GROUP 1", "GROUP 2", "GROUP 3", "OP" },
                    TargetTable = "ProductionFinal_Group"
                }
            },
            {
                4, new ProductionSectionConfig
                {
                    SectionName = "Winding",
                    TableName = "ProductionP1_Winding",
                    Columns = new[] { "GroupDate", "Group1", "Group2", "Group3", "OP" },
                    GroupColumns = new[] { "Group1", "Group2", "Group3", "OP" },
                    DisplayNames = new[] { "GROUP 1", "GROUP 2", "GROUP 3", "OP" },
                    TargetTable = "ProductionFinal_Group"
                }
            }
            };

        public ProductionSectionConfig GetSectionConfig(int section)
        {
            ProductionSectionConfig config;

            if (!SectionConfig.TryGetValue(section, out config))
                throw new ArgumentException("Invalid production section.");

            return config;
        }

        // ---- SQL helpers (column names come from config, never from user input) ----

        // ISNULL(P.c1, 0) + ISNULL(P.c2, 0) + ...
        private static string SumOf(string prefix, string[] cols) =>
            string.Join(" + ", cols.Select(c => $"ISNULL({prefix}{c}, 0)"));

        // P.c1 > 0 AND P.c2 > 0 ...
        private static string AllPositive(string prefix, string[] cols) =>
            string.Join(" AND ", cols.Select(c => $"{prefix}{c} > 0"));

        public async Task<bool> AddP1SAGroupPerformanceList<T>(T prod, int section)
        {
            if (prod == null)
                throw new ArgumentNullException(nameof(prod));

            var config = GetSectionConfig(section);

            if (string.IsNullOrWhiteSpace(config.TableName) || config.Columns == null || config.Columns.Length == 0)
                throw new InvalidOperationException("Invalid production section configuration.");

            bool dataExist = await SqlDataAcess_Test.ExistsAsync(
                $@"SELECT 1 FROM dbo.{config.TableName}
               WHERE GroupDate = @GroupDate",
                prod);

            if (dataExist)
                return false;

            string sql = $@"
            INSERT INTO dbo.{config.TableName}
                ({string.Join(", ", config.Columns)})
            VALUES
                ({string.Join(", ", config.Columns.Select(c => "@" + c))})";

            int result = await SqlDataAcess_Test.ExecuteAsync(sql, prod);

            return result > 0;
        }

        public async Task<bool> DeleteP1SAGroupList(int id, int section)
        {
            var config = GetSectionConfig(section);

            int result = await SqlDataAcess_Test.ExecuteAsync($@"
            DELETE FROM dbo.{config.TableName}
            WHERE RecordId = @RecordId",
                new { RecordId = id });

            return result > 0;
        }

        public async Task<bool> EditP1SAGroupPerformanceList<T>(T prod, int section)
        {
            if (prod == null)
                throw new ArgumentNullException(nameof(prod));

            var config = GetSectionConfig(section);

            string setColumns = string.Join(", ",
                config.Columns.Select(c => $"{c} = @{c}"));

            string sql = $@"
            UPDATE dbo.{config.TableName}
            SET {setColumns}
            WHERE RecordId = @RecordId";

            int result = await SqlDataAcess_Test.ExecuteAsync(sql, prod);

            return result > 0;
        }

        public async Task<List<T>> GetP1SAGroupDataList<T>(string months, int section)
        {
            var config = GetSectionConfig(section);

            string columns = string.Join(", ",
                new[] { "RecordId" }.Concat(config.Columns));

            string sql = $@"
            SELECT {columns}, Total, Average
            FROM dbo.{config.TableName}
            WHERE 1 = 1";

            var parameters = new DynamicParameters();

            if (!string.IsNullOrWhiteSpace(months))
            {
                DateTime startDate;

                if (!DateTime.TryParseExact(
                        months,
                        "yyyy-MM",
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None,
                        out startDate))
                {
                    throw new ArgumentException("Invalid month format. Expected yyyy-MM.");
                }

                sql += @"
            AND GroupDate >= @StartDate
            AND GroupDate < DATEADD(MONTH, 1, @StartDate)";

                parameters.Add("@StartDate", startDate);
            }

            sql += " ORDER BY RecordId DESC";

            var result = await SqlDataAcess_Test.QueryAsync<T>(sql, parameters);

            return result.ToList();
        }

        public async Task<TotalOutputP1SAChartModel> GetP1SAGroupDataSummary(int section)
        {
            var config = GetSectionConfig(section);
            string table = config.TableName;
            string[] cols = config.GroupColumns;

            var thisMonthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            bool hasCurrentMonthData = await SqlDataAcess_Test.QuerySingleAsync<bool>($@"
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.{table}
                WHERE GroupDate >= @MonthStart
                  AND GroupDate <  DATEADD(MONTH, 1, @MonthStart)
            ) THEN 1 ELSE 0 END;",
                new { MonthStart = thisMonthStart });

            // No data yet this month -> fall back to the previous month.
            var monthStart = hasCurrentMonthData ? thisMonthStart : thisMonthStart.AddMonths(-1);
            var monthEnd = monthStart.AddMonths(1);

            var param = new { StartDate = monthStart, EndDate = monthEnd };

            string total = SumOf("P.", cols);

            var summary = await SqlDataAcess_Test.QuerySingleAsync<TotalOutputP1SAChartModel>($@"
            SELECT
                SUM({total}) AS TotalOutput,
                AVG({total}) AS AverageOutput,
                AVG(ISNULL(P.TargetOutput, 0)) AS TargetOutput,
                ROUND(CAST(
                    AVG({total}) * 100.0 /
                    NULLIF(AVG(ISNULL(P.TargetOutput, 0)), 0)
                    AS DECIMAL(10, 2)), 0) AS AverageEfficiency
            FROM dbo.{table} P
            WHERE P.GroupDate >= @StartDate
              AND P.GroupDate <  @EndDate;", param);

            string groupValues = string.Join(",\n",
                cols.Select((c, i) => $"('{config.DisplayNames[i]}', ISNULL(P.{c}, 0))"));

            string groupOrder = string.Join("\n",
                config.DisplayNames.Select((n, i) => $"WHEN '{n}' THEN {i + 1}"));

            summary.totalGroup = (await SqlDataAcess_Test.QueryAsync<TotalP1SAOutputModel>($@"
            SELECT
                G.GroupName,
                SUM(G.Output) AS TotalOutput,
                AVG(CASE WHEN {AllPositive("P.", cols)} THEN G.Output END) AS AvgOutput,
                (
                    SELECT TOP 1 TargetOutput
                    FROM dbo.{config.TargetTable}
                    WHERE GroupName = G.GroupName
                ) AS TargetOutput,
                CAST(
                    AVG(CASE WHEN {AllPositive("P.", cols)} THEN G.Output END) * 100.0
                    /
                    NULLIF((
                        SELECT TOP 1 TargetOutput
                        FROM dbo.{config.TargetTable}
                        WHERE GroupName = G.GroupName
                    ), 0)
                    AS DECIMAL(10,2)
                ) AS Efficiency
            FROM dbo.{table} P
            CROSS APPLY (VALUES
                {groupValues}
            ) G(GroupName, Output)
            WHERE P.GroupDate >= @StartDate
              AND P.GroupDate <  @EndDate
            GROUP BY G.GroupName
            ORDER BY CASE G.GroupName
                {groupOrder}
            END;", param)).ToList();

            summary.daily = (await SqlDataAcess_Test.QueryAsync<DailyP1SAOutputModel>($@"
            SELECT
                FORMAT(P.GroupDate, 'd-MMM') AS [date],
                {total} AS [value]
            FROM dbo.{table} P
            WHERE P.GroupDate >= @StartDate
              AND P.GroupDate <  @EndDate
            ORDER BY P.GroupDate;", param)).ToList();

            return summary;
        }

        public async Task<List<T>> GetP1SAGroupProcessData<T>(int section)
        {
            var config = GetSectionConfig(section);
            string table = config.TableName;

            string columns = string.Join(", ",
                new[] { "RecordId" }.Concat(config.Columns));

            string total = SumOf("", config.GroupColumns);

            string sql = $@"
            DECLARE @ThisMonth DATE = DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);

            DECLARE @StartDate DATE =
                CASE
                    WHEN EXISTS (
                        SELECT 1
                        FROM dbo.{table}
                        WHERE GroupDate >= @ThisMonth
                          AND GroupDate <  DATEADD(MONTH, 1, @ThisMonth)
                    )
                    THEN @ThisMonth
                    ELSE DATEADD(MONTH, -1, @ThisMonth)
                END;

            DECLARE @EndDate DATE = DATEADD(MONTH, 1, @StartDate);

            SELECT {columns}, ({total}) AS Total
            FROM dbo.{table}
            WHERE GroupDate >= @StartDate
              AND GroupDate <  @EndDate
            ORDER BY RecordId;";

            //Debug.WriteLine(sql);

            var result = await SqlDataAcess_Test.QueryAsync<T>(sql);

            return result.ToList();
        }

        public async Task<ProductionP1_ScheduleTargetModel> GetScheduleTarget(int month, int year)
        {
            return await SqlDataAcess_Test.QuerySingleAsync<ProductionP1_ScheduleTargetModel>(
               @"
                SELECT Top 1 RequiredId
                      ,RequiredMonth
                      ,RequiredYear
                      ,TargetOutput
                      ,CompletionDate
                      ,ShipmentDate
                FROM ProductionDailyRequired
                WHERE RequiredMonth = @RequiredMonth AND RequiredYear = @RequiredYear",
               new { RequiredMonth = month, RequiredYear = year });
        }

        public async Task<bool> EditTargetShedule(ProductionP1_ScheduleTargetModel target)
        {
            int result = await SqlDataAcess_Test.ExecuteAsync(
                @"
                UPDATE ProductionDailyRequired
                SET TargetOutput = @TargetOutput,
                    CompletionDate = @CompletionDate,
                    ShipmentDate = @ShipmentDate
                WHERE RequiredMonth = @RequiredMonth AND RequiredYear = @RequiredYear",
                target);

            return result > 0;  
        }

        public Task<List<ProductionDailyOutput>> GetSubassemblyList()
        {
            return SqlDataAcess_Test.QueryAsync<ProductionDailyOutput>(
                @"
                SELECT *
                FROM ProductionDailyOutput
                ORDER BY ProductionDate DESC");
        }

        public Task<List<EmployeeAwardsModel>> GetListofP1SAWinners(int department)
        {
            return SqlDataAcess_Test.QueryAsync<EmployeeAwardsModel>($@"SELECT a.AwardsID,
                           a.Imagefile,
                           a.FullName,
                           a.EmployeeCode,
                           a.EmployeeId,
                           a.DepartmentID,
                           a.DefectDescript,
                           a.DateCreated,
                           b.ImageFileName AS ProfileImage
                    FROM Production1Awards AS a
                    OUTER APPLY (
                        SELECT TOP (1) e.ImageFileName
                        FROM P1SA_EmployeeImages_Backup AS e
                        WHERE e.EmployeeId = a.EmployeeId
                        ORDER BY e.EmployeeId  
                    ) AS b
                    WHERE a.DepartmentID = @DepartmentID
                    ORDER BY a.AwardsID DESC;", new
            {
                DepartmentID = department
            });
        }
    }
}