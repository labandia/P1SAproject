using ProgramPartListWeb.Areas.Production1.Interface;
using ProgramPartListWeb.Areas.Production1.Model;
using ProgramPartListWeb.Utilities.DataAccess;
using System;
using System.Collections.Generic;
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






        public async Task<IEnumerable<MoldingDailyLog>> GetDailyLogAsync(int month, int year)
        {
            return await SqlDataAcess_Test.QueryAsync<MoldingDailyLog>(
                @"
                DECLARE @Month INT = MONTH(GETDATE());
                DECLARE @Year INT = YEAR(GETDATE());
               SELECT
                    TOP 5
                    CAST(ProductionDate AS DATE)           AS ProductionDate,
                    SUM(ISNULL(MoldFrame, 0))              AS MoldFrame,
                    SUM(ISNULL(MoldImpeller, 0))           AS MoldImpeller,
                    SUM(ISNULL(Moldinsulator, 0))          AS MoldInsulator
                FROM dbo.ProductionDailyOutput
                WHERE MONTH(ProductionDate) = @Month
                  AND YEAR(ProductionDate)  = @Year
                GROUP BY CAST(ProductionDate AS DATE)
                ORDER BY CAST(ProductionDate AS DATE)");

        }

        public async Task<MoldingSummary> GetMonthlySummaryAsync(int month, int year)
        {
            return await SqlDataAcess_Test.QuerySingleOrDefaultAsync<MoldingSummary>(
                $@"DECLARE @Month INT = MONTH(GETDATE());
                   DECLARE @Year INT = YEAR(GETDATE());

                   WITH DailyTotals AS
                (
                    SELECT
                        CAST(ProductionDate AS DATE)  AS OutputDate,
                        SUM(ISNULL(MoldFrame, 0))     AS DayFrame,
                        SUM(ISNULL(MoldImpeller, 0))  AS DayImpeller,
                        SUM(ISNULL(Moldinsulator, 0)) AS DayInsulator
                    FROM dbo.ProductionDailyOutput
                    WHERE MONTH(ProductionDate) = @Month
                      AND YEAR(ProductionDate)  = @Year
                    GROUP BY CAST(ProductionDate AS DATE)
                ),
                DaysPerStation AS
                (
                    SELECT
                        SUM(CASE WHEN DayFrame > 0 THEN 1 ELSE 0 END)     AS DaysFrame,
                        SUM(CASE WHEN DayImpeller > 0 THEN 1 ELSE 0 END)  AS DaysImpeller,
                        SUM(CASE WHEN DayInsulator > 0 THEN 1 ELSE 0 END) AS DaysInsulator
                    FROM DailyTotals
                ),
                OutputData AS
                (
                    SELECT
                        ISNULL(SUM(ISNULL(PlanQty, 0)), 0)       AS TotalPlanQty,
                        ISNULL(SUM(ISNULL(MoldFrame, 0)), 0)     AS TotalMoldFrame,
                        ISNULL(SUM(ISNULL(MoldImpeller, 0)), 0)  AS TotalMoldImpeller,
                        ISNULL(SUM(ISNULL(Moldinsulator, 0)), 0) AS TotalMoldInsulator
                    FROM dbo.ProductionDailyOutput
                    WHERE MONTH(ProductionDate) = @Month
                      AND YEAR(ProductionDate)  = @Year
                )
                SELECT
                    o.TotalPlanQty,

                    -- MOLD FRAME
                    r.DailyTargetMoldFrame,
                    o.TotalMoldFrame AS DailyMoldFrame,
                    ISNULL(r.OpeningInventoryMoldFrame, 0) AS InventoryMoldFrame,
                    o.TotalMoldFrame + ISNULL(r.OpeningInventoryMoldFrame, 0) AS TotalAvailableMoldFrame,
                    ROUND(o.TotalMoldFrame * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementMoldFrame,
                    ROUND(o.TotalMoldFrame * 1.0 / NULLIF(d.DaysFrame, 0), 0) AS AverageMoldFrame,

                    -- MOLD IMPELLER
                    r.DailyTargetMoldImpeller,
                    o.TotalMoldImpeller AS DailyMoldImpeller,
                    ISNULL(r.OpeningInventoryMoldImpeller, 0) AS InventoryMoldImpeller,
                    o.TotalMoldImpeller + ISNULL(r.OpeningInventoryMoldImpeller, 0) AS TotalAvailableMoldImpeller,
                    ROUND(o.TotalMoldImpeller * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementMoldImpeller,
                    ROUND(o.TotalMoldImpeller * 1.0 / NULLIF(d.DaysImpeller, 0), 0) AS AverageMoldImpeller,

                    -- MOLD INSULATOR
                    r.DailyTargetMoldInsulator,
                    o.TotalMoldInsulator AS DailyMoldInsulator,
                    ISNULL(r.OpeningInventoryMoldInsulator, 0) AS InventoryMoldInsulator,
                    o.TotalMoldInsulator + ISNULL(r.OpeningInventoryMoldInsulator, 0) AS TotalAvailableMoldInsulator,
                    ROUND(o.TotalMoldInsulator * 100.0 / NULLIF(o.TotalPlanQty, 0), 0) AS AchievementMoldInsulator,
                    ROUND(o.TotalMoldInsulator * 1.0 / NULLIF(d.DaysInsulator, 0), 0) AS AverageMoldInsulator
                FROM OutputData o
                CROSS JOIN DaysPerStation d
                INNER JOIN dbo.ProductionDailyRequired r
                    ON r.RequiredMonth = @Month
                   AND r.RequiredYear  = @Year; "
            );
        }




    }
}