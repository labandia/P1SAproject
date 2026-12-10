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
    }
}