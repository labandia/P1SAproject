using ProgramPartListWeb.Areas.Production1.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProgramPartListWeb.Areas.Production1.Interface
{
    public interface ISubassemblyRepository
    {
        Task<List<ProductionDailyOutput>> GetSubassemblyList();

        // ==================================================
        // =======  Scheduled Production Output Target =======
        // ===================================================
        Task<ProductionP1_ScheduleTargetModel> GetScheduleTarget(int month, int year);
        Task<bool> EditTargetShedule(ProductionP1_ScheduleTargetModel target);



        Task<TotalOutputP1SAChartModel> GetP1SAGroupDataSummary(int section);
        Task<List<T>> GetP1SAGroupProcessData<T>(int section);

        Task<List<T>> GetP1SAGroupDataList<T>(string months, int section);

        Task<bool> AddP1SAGroupPerformanceList<T>(T prod, int section);

        Task<bool> EditP1SAGroupPerformanceList<T>(T prod, int section);

        Task<bool> DeleteP1SAGroupList(int ID, int section);


        // ==================================================
        // =======  FOR P1SA LSIT WINNERS  ==================
        // ===================================================
        Task<List<EmployeeAwardsModel>> GetListofP1SAWinners(int department);
    }
}
