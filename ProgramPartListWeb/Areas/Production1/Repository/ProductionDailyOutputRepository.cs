using ProgramPartListWeb.Areas.Production1.Interface;
using ProgramPartListWeb.Areas.Production1.Model;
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

        public Task<List<ProductionDailyOutput>> GetByMonthAsync(int year, int month)
        {
            throw new NotImplementedException();
        }

        public Task<int> InsertAsync(ProductionDailyOutput model)
        {
            throw new NotImplementedException();
        }

        public Task<bool> UpdateAsync(ProductionDailyOutput model)
        {
            throw new NotImplementedException();
        }
    }
}