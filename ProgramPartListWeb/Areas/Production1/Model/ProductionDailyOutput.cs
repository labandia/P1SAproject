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

    // ===================================================================
    // ===================== ALL GROUP DASHBOARD MODEL ==================
    // ===================================================================
    public class ProductionAllDashboardViewModel
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public List<ProductionGroupViewModel> Groups { get; set; } = new List<ProductionGroupViewModel>();
    }
    public class ProductionGroupViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public bool HasData { get; set; }
        public List<ProductionStationViewModel> Stations { get; set; } = new List<ProductionStationViewModel>();
        public List<ProductionDailyLogRow> DailyLog { get; set; } = new List<ProductionDailyLogRow>();
    }

    public class ProductionStationViewModel
    {
        public string Key { get; set; }
        public string Title { get; set; }
        public ProductionStationCard Card { get; set; }   // null when no targets exist for the month
    }




    // ===================================================================
    // ===================== PRODUCTION DASHBOARD MODEL ==================
    // ===================================================================
    public class ProductionStationInfo
    {
        public string Key { get; set; }     // e.g. "MoldFrame"
        public string Title { get; set; }   // e.g. "Mold Frame"
    }

    public class ProductionDailyLogRow
    {
        public DateTime ProductionDate { get; set; }
        public Dictionary<string, int> Outputs { get; set; } = new Dictionary<string, int>();
    }

    public class ProductionStationCard
    {
        public string Name { get; set; }
        public int? DailyTarget { get; set; }
        public int DailyOutput { get; set; }
        public int Inventory { get; set; }
        public int TotalAvailable { get; set; }
        public decimal? Achievement { get; set; }
        public decimal? AveragePerDay { get; set; }
    }

    public class ProductionDashboardViewModel
    {
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public bool HasData { get; set; }

        public List<ProductionStationInfo> Stations { get; set; } = new List<ProductionStationInfo>();
        public Dictionary<string, ProductionStationCard> Cards { get; set; } = new Dictionary<string, ProductionStationCard>();
        public List<ProductionDailyLogRow> DailyLog { get; set; } = new List<ProductionDailyLogRow>();
    }











    public class EmployeeAwardsModel
    {
        public int AwardsID { get; set; }
        public string Imagefile { get; set; }          // NVARCHAR(260), NULL
        public string FullName { get; set; }           // NVARCHAR(150), NOT NULL
        public string EmployeeCode { get; set; }       // NVARCHAR(50), NULL
        public int? EmployeeId { get; set; }           // INT, NULL
        public int? DepartmentID { get; set; }         // INT, NULL
        public string DefectDescript { get; set; }     // NVARCHAR(500), NULL
        public DateTime DateCreated { get; set; }      // DATETIME2(0), NOT NULL
        public bool IsCheck { get; set; }
        public string ProfileImage { get; set; }
    }

}