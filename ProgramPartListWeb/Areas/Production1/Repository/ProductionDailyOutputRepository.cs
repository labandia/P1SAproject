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
    public class ProductionDailyOutputRepository : IProductionDailyOutputRepository
    {
        private const string SelectColumns = @"
            Id, DayName, ProductionDate, PlanQty, FAOutput, RotorImpAssy, Impeller, SMT, PCB,
            Winding, Soldering, MoldFrame, MoldImpeller, Moldinsulator, AluminumFrame,
            FrameTotalOutput, CreatedAt, UpdatedAt";


        public Task<IEnumerable<ProductionDailyGroupSection>> GetAllAsync()
        {
            throw new NotImplementedException();
        }

        public async Task<List<ProductionDailyOutput>> GetByMonthAsync(
              int year,
              int month)
        {
            string sql = @"
                SELECT
                    Id,
                    ProductionDate,
                    DayName,
                    PlanQty,
                    FAOutput,
                    RotorImpAssy,
                    Impeller,
                    SMT,
                    PCB,
                    Winding,
                    Soldering,
                    MoldFrame,
                    MoldImpeller,
                    Moldinsulator,
                    AluminumFrame,
                    FrameTotalOutput,
                    CreatedAt,
                    UpdatedAt
                FROM dbo.ProductionDailyOutput
                WHERE ProductionDate >= @StartDate
                  AND ProductionDate < @EndDate
                ORDER BY ProductionDate ASC;
            ";

            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1);

            var result = await SqlDataAcess_Test.QueryAsync<ProductionDailyOutput>(
                sql,
                new
                {
                    StartDate = startDate,
                    EndDate = endDate
                }
            );

            return result.ToList();
        }

      

        public async Task<ProductionDailyRequiredModel> GetRequiredByMonthAsync(
            int year,
            int month)
        {
            const string sql = @"
                SELECT TOP (1)
                    RequiredId,
                    RequiredMonth,
                    RequiredYear,
                    DateCreated,
                    TargetOutput,

                    DailyTargetPlanQty,
                    DailyTargetFAOutput,
                    DailyTargetRotorImpAssy,
                    DailyTargetImpeller,
                    DailyTargetSMT,
                    DailyTargetPCB,
                    DailyTargetWinding,
                    DailyTargetSoldering,
                    DailyTargetMoldFrame,
                    DailyTargetMoldImpeller,
                    DailyTargetMoldInsulator,
                    DailyTargetAluminumFrame,
                    DailyTargetFrameTotalOutput,

                    OpeningInventoryFAOutput,
                    OpeningInventoryRotorImpAssy,
                    OpeningInventoryImpeller,
                    OpeningInventorySMT,
                    OpeningInventoryPCB,
                    OpeningInventoryWinding,
                    OpeningInventorySoldering,
                    OpeningInventoryMoldFrame,
                    OpeningInventoryMoldImpeller,
                    OpeningInventoryMoldInsulator,
                    OpeningInventoryAluminumFrame,
                    OpeningInventoryFrameTotalOutput,
                    OpeningInventoryPlanQty

                FROM dbo.ProductionDailyRequired
                WHERE RequiredYear = @Year
                  AND RequiredMonth = @Month
                ORDER BY RequiredId DESC;
            ";

            return await SqlDataAcess_Test
                .QuerySingleOrDefaultAsync<ProductionDailyRequiredModel>(
                    sql,
                    new
                    {
                        Year = year,
                        Month = month
                    });
        }


        public Task<int> InsertAsync(ProductionDailyOutput model)
        {
            throw new NotImplementedException();
        }

        public Task<bool> UpdateAsync(ProductionDailyOutput model)
        {
            throw new NotImplementedException();
        }

        public async Task<bool> UpdateCellAsync(
            DateTime productionDate,
            string column,
            int? value)
        {
            var allowedColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "PlanQty",
                "FAOutput",
                "RotorImpAssy",
                "Impeller",
                "SMT",
                "PCB",
                "Winding",
                "Soldering",
                "MoldFrame",
                "MoldImpeller",
                "Moldinsulator",
                "AluminumFrame"
            };

            if (!allowedColumns.Contains(column))
                throw new ArgumentException("Invalid column name.");

            string sql = $@"
                    IF EXISTS (
                        SELECT 1
                        FROM dbo.ProductionDailyOutput
                        WHERE ProductionDate = @ProductionDate
                    )
                    BEGIN
                        UPDATE dbo.ProductionDailyOutput
                        SET [{column}] = @Value,
                            UpdatedAt = SYSDATETIME()
                        WHERE ProductionDate = @ProductionDate;
                    END
                    ELSE
                    BEGIN
                        INSERT INTO dbo.ProductionDailyOutput
                        (
                            ProductionDate,
                            [{column}],
                            CreatedAt
                        )
                        VALUES
                        (
                            @ProductionDate,
                            @Value,
                            SYSDATETIME()
                        );
                    END
                ";

            await SqlDataAcess_Test.ExecuteAsync(sql, new
            {
                ProductionDate = productionDate.Date,
                Value = value
            });

            return true;
        }






//        public async Task<IEnumerable<ProductionDailyLog>> GetDailyLogAsync(int month, int year)
//        {
//            var start = new DateTime(year, month, 1);
//            var end = start.AddMonths(1);

//            return await SqlDataAcess_Test.QueryAsync<ProductionDailyLog>(@"
//                SELECT
//                    CAST(ProductionDate AS DATE)     AS ProductionDate,
//                    SUM(ISNULL(PlanQty, 0))          AS PlanQty,
//                    SUM(ISNULL(RotorImpAssy, 0))     AS RotorImpellerAssy,
//                    SUM(ISNULL(Impeller, 0))         AS Impeller,
//                    SUM(ISNULL(SMT, 0))              AS SMT,
//                    SUM(ISNULL(PCB, 0))              AS PCB,
//                    SUM(ISNULL(Winding, 0))          AS Winding,
//                    SUM(ISNULL(Soldering, 0))        AS Soldering,
//                    SUM(ISNULL(MoldFrame, 0))        AS MoldFrame,
//                    SUM(ISNULL(MoldImpeller, 0))     AS MoldImpeller,
//                    SUM(ISNULL(Moldinsulator, 0))    AS MoldInsulator,
//                    SUM(ISNULL(AluminumFrame, 0))    AS AluminumFrame
//                FROM dbo.ProductionDailyOutput
//                WHERE ProductionDate >= @Start
//                  AND ProductionDate <  @End
//                GROUP BY CAST(ProductionDate AS DATE)
//                ORDER BY CAST(ProductionDate AS DATE)",
//                new { Start = start, End = end });
//        }

//        public async Task<ProductionSummary> GetMonthlySummaryAsync(int month, int year)
//        {
//            return await SqlDataAcess_Test.QuerySingleOrDefaultAsync<ProductionSummary>(
//                $@"
//DECLARE @Month INT = MONTH(GETDATE());
//DECLARE @Year INT = YEAR(GETDATE());

//WITH DailyTotals AS
//(
//    SELECT
//        CAST(ProductionDate AS DATE) AS OutputDate,
//        SUM(ISNULL(RotorImpAssy, 0)) AS DayRotorImpAssy,
//        SUM(ISNULL(SMT, 0)) AS DaySMT,
//        SUM(ISNULL(PCB, 0)) AS DayPCB,
//        SUM(ISNULL(Winding, 0)) AS DayWinding,
//        SUM(ISNULL(Soldering, 0)) AS DaySoldering,
//        SUM(ISNULL(MoldFrame, 0)) AS DayMoldFrame,
//        SUM(ISNULL(Impeller, 0)) AS DayImpeller,
//        SUM(ISNULL(MoldImpeller, 0)) AS DayMoldImpeller,
//        SUM(ISNULL(MoldInsulator, 0)) AS DayMoldInsulator,
//        SUM(ISNULL(AluminumFrame, 0)) AS DayAluminumFrame
//    FROM dbo.ProductionDailyOutput
//    WHERE MONTH(ProductionDate) = @Month
//      AND YEAR(ProductionDate) = @Year
//    GROUP BY CAST(ProductionDate AS DATE)
//),
//DaysPerStation AS
//(
//    SELECT
//        TOP 5
//        SUM(CASE WHEN DayRotorImpAssy > 0 THEN 1 ELSE 0 END) AS DaysRotorImpAssy,
//        SUM(CASE WHEN DaySMT > 0 THEN 1 ELSE 0 END) AS DaysSMT,
//        SUM(CASE WHEN DayPCB > 0 THEN 1 ELSE 0 END) AS DaysPCB,
//        SUM(CASE WHEN DayWinding > 0 THEN 1 ELSE 0 END) AS DaysWinding,
//        SUM(CASE WHEN DaySoldering > 0 THEN 1 ELSE 0 END) AS DaysSoldering,
//        SUM(CASE WHEN DayMoldFrame > 0 THEN 1 ELSE 0 END) AS DaysMoldFrame,
//        SUM(CASE WHEN DayImpeller > 0 THEN 1 ELSE 0 END) AS DaysImpeller,
//        SUM(CASE WHEN DayMoldImpeller > 0 THEN 1 ELSE 0 END) AS DaysMoldImpeller,
//        SUM(CASE WHEN DayMoldInsulator > 0 THEN 1 ELSE 0 END) AS DaysMoldInsulator,
//        SUM(CASE WHEN DayAluminumFrame > 0 THEN 1 ELSE 0 END) AS DaysAluminumFrame
//    FROM DailyTotals
//),
//OutputData AS
//(
//    SELECT
//        ISNULL(SUM(PlanQty), 0) AS TotalPlanQty,

//        SUM(ISNULL(RotorImpAssy, 0)) AS TotalRotorImpAssy,
//        SUM(ISNULL(SMT, 0)) AS TotalSMT,
//        SUM(ISNULL(PCB, 0)) AS TotalPCB,
//        SUM(ISNULL(Winding, 0)) AS TotalWinding,
//        SUM(ISNULL(Soldering, 0)) AS TotalSoldering,
//        SUM(ISNULL(MoldFrame, 0)) AS TotalMoldFrame,
//        SUM(ISNULL(Impeller, 0)) AS TotalImpeller,
//        SUM(ISNULL(MoldImpeller, 0)) AS TotalMoldImpeller,
//        SUM(ISNULL(MoldInsulator, 0)) AS TotalMoldInsulator,
//        SUM(ISNULL(AluminumFrame, 0)) AS TotalAluminumFrame,

//        COUNT(*) AS RecordCount
//    FROM dbo.ProductionDailyOutput
//    WHERE MONTH(ProductionDate) = @Month
//      AND YEAR(ProductionDate) = @Year
//)
//SELECT
   
//    @Year AS [Year],
//    @Month AS [Month],
//    CAST(CASE WHEN o.RecordCount > 0 THEN 1 ELSE 0 END AS BIT) AS HasData,
//    o.TotalPlanQty,

//    -- ROTOR IMPELLER ASSEMBLY
//    r.DailyTargetRotorImpAssy,
//    o.TotalRotorImpAssy AS DailyRotorImpAssy,
//    ISNULL(r.OpeningInventoryRotorImpAssy, 0) AS InventoryRotorImpAssy,
//    o.TotalRotorImpAssy + ISNULL(r.OpeningInventoryRotorImpAssy, 0) AS TotalAvailableRotorImpAssy,
//    ROUND(o.TotalRotorImpAssy * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementRotorImpAssy,
//    ROUND(o.TotalRotorImpAssy * 1.0 / NULLIF(d.DaysRotorImpAssy, 0), 0) AS AverageRotorImpAssy,

//    -- SMT
//    r.DailyTargetSMT,
//    o.TotalSMT AS DailySMT,
//    ISNULL(r.OpeningInventorySMT, 0) AS InventorySMT,
//    o.TotalSMT + ISNULL(r.OpeningInventorySMT, 0) AS TotalAvailableSMT,
//    ROUND(o.TotalSMT * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementSMT,
//    ROUND(o.TotalSMT * 1.0 / NULLIF(d.DaysSMT, 0), 0) AS AverageSMT,

//    -- PCB
//    r.DailyTargetPCB,
//    o.TotalPCB AS DailyPCB,
//    ISNULL(r.OpeningInventoryPCB, 0) AS InventoryPCB,
//    o.TotalPCB + ISNULL(r.OpeningInventoryPCB, 0) AS TotalAvailablePCB,
//    ROUND(o.TotalPCB * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementPCB,
//    ROUND(o.TotalPCB * 1.0 / NULLIF(d.DaysPCB, 0), 0) AS AveragePCB,

//    -- WINDING
//    r.DailyTargetWinding,
//    o.TotalWinding AS DailyWinding,
//    ISNULL(r.OpeningInventoryWinding, 0) AS InventoryWinding,
//    o.TotalWinding + ISNULL(r.OpeningInventoryWinding, 0) AS TotalAvailableWinding,
//    ROUND(o.TotalWinding * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementWinding,
//    ROUND(o.TotalWinding * 1.0 / NULLIF(d.DaysWinding, 0), 0) AS AverageWinding,

//    -- SOLDERING
//    r.DailyTargetSoldering,
//    o.TotalSoldering AS DailySoldering,
//    ISNULL(r.OpeningInventorySoldering, 0) AS InventorySoldering,
//    o.TotalSoldering + ISNULL(r.OpeningInventorySoldering, 0) AS TotalAvailableSoldering,
//    ROUND(o.TotalSoldering * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementSoldering,
//    ROUND(o.TotalSoldering * 1.0 / NULLIF(d.DaysSoldering, 0), 0) AS AverageSoldering,

//    -- MOLD FRAME
//    r.DailyTargetMoldFrame,
//    o.TotalMoldFrame AS DailyMoldFrame,
//    ISNULL(r.OpeningInventoryMoldFrame, 0) AS InventoryMoldFrame,
//    o.TotalMoldFrame + ISNULL(r.OpeningInventoryMoldFrame, 0) AS TotalAvailableMoldFrame,
//    ROUND(o.TotalMoldFrame * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementMoldFrame,
//    ROUND(o.TotalMoldFrame * 1.0 / NULLIF(d.DaysMoldFrame, 0), 0) AS AverageMoldFrame,

//    -- IMPELLER
//    r.DailyTargetImpeller,
//    o.TotalImpeller AS DailyImpeller,
//    ISNULL(r.OpeningInventoryImpeller, 0) AS InventoryImpeller,
//    o.TotalImpeller + ISNULL(r.OpeningInventoryImpeller, 0) AS TotalAvailableImpeller,
//    ROUND(o.TotalImpeller * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementImpeller,
//    ROUND(o.TotalImpeller * 1.0 / NULLIF(d.DaysImpeller, 0), 0) AS AverageImpeller,

//    -- MOLD IMPELLER
//    r.DailyTargetMoldImpeller,
//    o.TotalMoldImpeller AS DailyMoldImpeller,
//    ISNULL(r.OpeningInventoryMoldImpeller, 0) AS InventoryMoldImpeller,
//    o.TotalMoldImpeller + ISNULL(r.OpeningInventoryMoldImpeller, 0) AS TotalAvailableMoldImpeller,
//    ROUND(o.TotalMoldImpeller * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementMoldImpeller,
//    ROUND(o.TotalMoldImpeller * 1.0 / NULLIF(d.DaysMoldImpeller, 0), 0) AS AverageMoldImpeller,

//    -- MOLD INSULATOR
//    r.DailyTargetMoldInsulator,
//    o.TotalMoldInsulator AS DailyMoldInsulator,
//    ISNULL(r.OpeningInventoryMoldInsulator, 0) AS InventoryMoldInsulator,
//    o.TotalMoldInsulator + ISNULL(r.OpeningInventoryMoldInsulator, 0) AS TotalAvailableMoldInsulator,
//    ROUND(o.TotalMoldInsulator * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementMoldInsulator,
//    ROUND(o.TotalMoldInsulator * 1.0 / NULLIF(d.DaysMoldInsulator, 0), 0) AS AverageMoldInsulator,

//    -- ALUMINUM FRAME
//    r.DailyTargetAluminumFrame,
//    o.TotalAluminumFrame AS DailyAluminumFrame,
//    ISNULL(r.OpeningInventoryAluminumFrame, 0) AS InventoryAluminumFrame,
//    o.TotalAluminumFrame + ISNULL(r.OpeningInventoryAluminumFrame, 0) AS TotalAvailableAluminumFrame,
//    ROUND(o.TotalAluminumFrame * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementAluminumFrame,
//    ROUND(o.TotalAluminumFrame * 1.0 / NULLIF(d.DaysAluminumFrame, 0), 0) AS AverageAluminumFrame

//FROM OutputData o
//CROSS JOIN DaysPerStation d
//LEFT JOIN dbo.ProductionDailyRequired r
//    ON r.RequiredMonth = @Month
//   AND r.RequiredYear = @Year;
//"
//            );
//        }



        public async Task<List<Dictionary<string, object>>> GetDailyOutputAsync(DepartmentDef dept, int month, int year)
        {
            var start = new DateTime(year, month, 1);
            var end = start.AddMonths(1);

            var stationColumns = string.Join(",\n    ",
                dept.Stations.Select(s => $"SUM(ISNULL([{s.OutputColumn}], 0)) AS [{s.Key}]"));

            var sql = $@"
        SELECT
            CAST(ProductionDate AS DATE) AS ProductionDate,
            SUM(ISNULL(PlanQty, 0))      AS PlanQty,
            {stationColumns}
        FROM dbo.ProductionDailyOutput
        WHERE ProductionDate >= @Start
          AND ProductionDate <  @End
        GROUP BY CAST(ProductionDate AS DATE)
        ORDER BY CAST(ProductionDate AS DATE);";

            var rows = await SqlDataAcess_Test.QueryAsync<dynamic>(sql, new { Start = start, End = end });

            return rows
                .Select(r => new Dictionary<string, object>((IDictionary<string, object>)r))
                .ToList();
        }

        public async Task<Dictionary<string, object>> GetRequiredAsync(DepartmentDef dept, int month, int year)
        {
            var columns = string.Join(",\n    ",
                dept.Stations.SelectMany(s => new[]
                {
                    $"[{s.TargetColumn}] AS [{s.Key}_Target]",
                    $"[{s.InventoryColumn}] AS [{s.Key}_Inventory]"
                }));

            var sql = $@"
                SELECT
                    {columns}
                FROM dbo.ProductionDailyRequired
                WHERE RequiredMonth = @Month
                  AND RequiredYear  = @Year;";

            var row = await SqlDataAcess_Test.QuerySingleOrDefaultAsync<dynamic>(sql, new { Month = month, Year = year });

            return row == null
                ? null
                : new Dictionary<string, object>((IDictionary<string, object>)row);
        }

        public Task<int> GetTheLatestPlanQuantity()
        {
            var datenow = DateTime.Now;

            return SqlDataAcess_Test.ExecuteScalarAsync<int>(@"
                SELECT TOP 1 PlanQty
                FROM dbo.ProductionDailyOutput
                WHERE ProductionDate <= @Today
                ORDER BY ProductionDate DESC;",
                new { Today = datenow });
        }
    }
}