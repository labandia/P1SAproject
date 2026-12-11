using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ProgramPartListWeb.Areas.Production1.Model
{
    public class ProductionDailyOutput
    {
        public int Id { get; set; }

        // Derived on the server from ProductionDate, so it is never edited by the user.
        [Display(Name = "Day")]
        public string DayName { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Production Date")]
        public DateTime ProductionDate { get; set; }

        [Range(0, int.MaxValue)][Display(Name = "Plan Qty")] public int? PlanQty { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "FA Output")] public int? FAOutput { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Rotor Imp. Assy")] public int? RotorImpAssy { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Impeller")] public int? Impeller { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "SMT")] public int? SMT { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "PCB")] public int? PCB { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Winding")] public int? Winding { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Soldering")] public int? Soldering { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Mold Frame")] public int? MoldFrame { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Mold Impeller")] public int? MoldImpeller { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Mold Insulator")] public int? Moldinsulator { get; set; }
        [Range(0, int.MaxValue)][Display(Name = "Aluminum Frame")] public int? AluminumFrame { get; set; }

        // Computed by SQL Server (PERSISTED). Read-only: never included in INSERT or UPDATE.
        [Display(Name = "Frame Total")]
        public int? FrameTotalOutput { get; set; }

      
    }


    /// <summary>Maps to dbo.ProductionDailyGroupSection (read-only lookup).</summary>
    public class ProductionDailyGroupSection
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public int SectionID { get; set; }
        public int OrderSet { get; set; }
    }


    public class ProductionDailyOutputCellUpdate
    {
        public DateTime ProductionDate { get; set; }

        public string Column { get; set; }

        public int? Value { get; set; }
    }



    public class ProductionDailyRequiredModel
    {
        public int RequiredId { get; set; }
        public int RequiredMonth { get; set; }
        public int RequiredYear { get; set; }
        public DateTime? DateCreated { get; set; }

        public int? TargetOutput { get; set; }

        // Daily Targets
        public int? DailyTargetPlanQty { get; set; }
        public int? DailyTargetFAOutput { get; set; }
        public int? DailyTargetRotorImpAssy { get; set; }
        public int? DailyTargetImpeller { get; set; }
        public int? DailyTargetSMT { get; set; }
        public int? DailyTargetPCB { get; set; }
        public int? DailyTargetWinding { get; set; }
        public int? DailyTargetSoldering { get; set; }
        public int? DailyTargetMoldFrame { get; set; }
        public int? DailyTargetMoldImpeller { get; set; }
        public int? DailyTargetMoldInsulator { get; set; }
        public int? DailyTargetAluminumFrame { get; set; }
        public int? DailyTargetFrameTotalOutput { get; set; }

        // Opening Inventory
        public int? OpeningInventoryFAOutput { get; set; }
        public int? OpeningInventoryRotorImpAssy { get; set; }
        public int? OpeningInventoryImpeller { get; set; }
        public int? OpeningInventorySMT { get; set; }
        public int? OpeningInventoryPCB { get; set; }
        public int? OpeningInventoryWinding { get; set; }
        public int? OpeningInventorySoldering { get; set; }
        public int? OpeningInventoryMoldFrame { get; set; }
        public int? OpeningInventoryMoldImpeller { get; set; }
        public int? OpeningInventoryMoldInsulator { get; set; }
        public int? OpeningInventoryAluminumFrame { get; set; }
        public int? OpeningInventoryFrameTotalOutput { get; set; }
        public int? OpeningInventoryPlanQty { get; set; }
    }









 




    public class MoldingSummary
    {
        public int TotalPlanQty { get; set; }

        // MOLD FRAME
        public int? DailyTargetMoldFrame { get; set; }
        public int DailyMoldFrame { get; set; }
        public int InventoryMoldFrame { get; set; }
        public int TotalAvailableMoldFrame { get; set; }
        public decimal? AchievementMoldFrame { get; set; }
        public decimal? AverageMoldFrame { get; set; }

        // MOLD IMPELLER
        public int? DailyTargetMoldImpeller { get; set; }
        public int DailyMoldImpeller { get; set; }
        public int InventoryMoldImpeller { get; set; }
        public int TotalAvailableMoldImpeller { get; set; }
        public decimal? AchievementMoldImpeller { get; set; }
        public decimal? AverageMoldImpeller { get; set; }

        // MOLD INSULATOR
        public int? DailyTargetMoldInsulator { get; set; }
        public int DailyMoldInsulator { get; set; }
        public int InventoryMoldInsulator { get; set; }
        public int TotalAvailableMoldInsulator { get; set; }
        public decimal? AchievementMoldInsulator { get; set; }
        public decimal? AverageMoldInsulator { get; set; }
    }

    public class MoldingDailyLog
    {
        public DateTime ProductionDate { get; set; }
        public int MoldFrame { get; set; }
        public int MoldImpeller { get; set; }
        public int MoldInsulator { get; set; }
    }

    public class MoldingStationCard
    {
        public string Name { get; set; }
        public int? DailyTarget { get; set; }
        public int DailyOutput { get; set; }
        public int Inventory { get; set; }
        public int TotalAvailable { get; set; }
        public decimal? Achievement { get; set; }
        public decimal? AveragePerDay { get; set; }
    }

    public class MoldingDashboardViewModel
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public bool HasData { get; set; }

        public MoldingStationCard FrameCard { get; set; }
        public MoldingStationCard ImpellerCard { get; set; }
        public MoldingStationCard InsulatorCard { get; set; }

        public List<MoldingDailyLog> DailyLog { get; set; } = new List<MoldingDailyLog>();
    }

    public class StationSummary
    {
        public string Name { get; set; }
        public int? DailyTarget { get; set; }
        public int TotalOutput { get; set; }
        public int OpeningInventory { get; set; }
        public int TotalAvailable { get; set; }
        public decimal? Achievement { get; set; }
        public decimal AveragePerDay { get; set; }
    }
}