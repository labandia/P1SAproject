using ProgramPartListWeb.Areas.Production1.Model;
using ProgramPartListWeb.Areas.Production1.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProgramPartListWeb.Areas.Production1.Interface
{
    public interface IProductionDailyOutputRepository
    {

        Task<ProductionDailyRequiredModel> GetRequiredByMonthAsync(
            int year,
            int month
        );


        /// <summary>Returns all days in the given calendar month, ordered by date.</summary>
        Task<List<ProductionDailyOutput>> GetByMonthAsync(int year, int month);

        /// <summary>Inserts a row and returns the new Id.</summary>
        Task<int> InsertAsync(ProductionDailyOutput model);

        /// <summary>Updates an existing row. Returns true if a row was changed.</summary>
        Task<bool> UpdateAsync(ProductionDailyOutput model);
        Task<IEnumerable<ProductionDailyGroupSection>> GetAllAsync();

        Task<bool> UpdateCellAsync(
          DateTime productionDate,
          string column,
          int? value);







        //Task<ProductionSummary> GetMonthlySummaryAsync(int month, int year);
        //Task<IEnumerable<ProductionDailyLog>> GetDailyLogAsync(int month, int year);
        Task<int> GetTheLatestPlanQuantity();
        Task<List<Dictionary<string, object>>> GetDailyOutputAsync(DepartmentDef dept, int month, int year);
        Task<Dictionary<string, object>> GetRequiredAsync(DepartmentDef dept, int month, int year);
    }
}
