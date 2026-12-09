using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ProgramPartListWeb.Areas.Production1.Model
{
    // =====================================================================
    // =================== P1SA OVERALL PERFORMANCE SUMMARY ================
    // =====================================================================
    public class TotalOutputP1SAChartModel
    {
        public int TotalOutput { get; set; }
        public int AverageOutput { get; set; }
        public int TargetOutput { get; set; }
        public int AverageEfficiency { get; set; }

        public List<TotalP1SAOutputModel> totalGroup { get; set; }

        public List<DailyP1SAOutputModel> daily { get; set; }

    }

    public class TotalP1SAOutputModel
    {
        public string GroupName { get; set; }
        public int TotalOutput { get; set; }
        public int AvgOutput { get; set; }
        public int TargetOutput { get; set; }
        public int Efficiency { get; set; }
    }

    public class DailyP1SAOutputModel
    {
        public string date { get; set; }
        public int value { get; set; }
    }
    // =====================================================================



    public class ProductionP1_MoldingModel
    {
        public int RecordId { get; set; }

        public DateTime GroupDate { get; set; }

        public int? MoldFrame { get; set; }

        public int? MoldImpeller { get; set; }

        public int? MoldInsulator { get; set; }

        //public int? ServoMotor { get; set; }

        public int? TargetOutput { get; set; }

        // Computed columns (SQL Generated)
        //public int Total { get; set; }

        //public decimal? Average { get; set; }
    }


    public class ProductionP1_PressModel
    {
        public int RecordId { get; set; }

        public DateTime GroupDate { get; set; }

        public int? RotorCover { get; set; }

        public int? Aluminum { get; set; }

        public int? Stator { get; set; }

        public int? ServoMotor { get; set; }

        public int? TargetOutput { get; set; }

        // Computed columns (SQL Generated)
        public int Total { get; set; }

        public decimal? Average { get; set; }
    }


    public class ProductionP1_ScheduleTargetModel
    {
        public int RequiredId { get; set; }

        public DateTime DateCreated { get; set; }

        public int? RequiredMonth { get; set; }

        public int? RequiredYear { get; set; }

        public int? TargetOutput { get; set; }

        public DateTime CompletionDate { get; set; }
        public DateTime ShipmentDate { get; set; }

   
    }

}