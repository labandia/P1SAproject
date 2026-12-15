using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ProgramPartListWeb.Areas.Production1.Repository
{
    public static class ProductionDepartments
    {
        // Column names are only ever taken from this list, never from user input,
        // so it is safe to build SQL column lists from them.
        public static readonly IReadOnlyDictionary<int, DepartmentDef> All =
            new Dictionary<int, DepartmentDef>
            {
                [1] = Dept(1, "Molding",
                    S("MoldFrame", "Mold Frame", "MoldFrame"),
                    S("MoldImpeller", "Mold Impeller", "MoldImpeller"),
                    S("MoldInsulator", "Mold Insulator", "MoldInsulator")),

                [2] = Dept(2, "Press",
                    S("AluminumFrame", "Aluminum Frame", "AluminumFrame")),

                [3] = Dept(3, "Rotor",
                    S("RotorImpellerAssy", "RotorImpeller Assy", "RotorImpAssy"),
                    S("Impeller", "Impeller", "Impeller")),

                [5] = Dept(5, "Circuit",
                    S("SMT", "SMT", "SMT"),
                    S("PCB", "PCB", "PCB")),

                [4] = Dept(4, "Winding",
                    S("Winding", "Winding", "Winding"),
                    S("Soldering", "Soldering", "Soldering"))
            };

        private static DepartmentDef Dept(int id, string name, params StationDef[] stations)
            => new DepartmentDef(id, name, stations);

        private static StationDef S(string key, string title, string outputColumn)
            => new StationDef(key, title, outputColumn);
    }

    /* ---------- Department configuration (single source of truth) ---------- */
    public sealed class StationDef
    {
        public string Key { get; }              // JSON key sent to the client
        public string Title { get; }            // Card / legend / column header text
        public string OutputColumn { get; }     // Column in dbo.ProductionDailyOutput
        public string TargetColumn { get; }     // Column in dbo.ProductionDailyRequired
        public string InventoryColumn { get; }  // Column in dbo.ProductionDailyRequired

        public StationDef(string key, string title, string outputColumn)
        {
            Key = key;
            Title = title;
            OutputColumn = outputColumn;
            TargetColumn = "DailyTarget" + outputColumn;
            InventoryColumn = "OpeningInventory" + outputColumn;
        }
    }

    public sealed class DepartmentDef
    {
        public int Id { get; }
        public string Name { get; }
        public IReadOnlyList<StationDef> Stations { get; }

        public DepartmentDef(int id, string name, IReadOnlyList<StationDef> stations)
        {
            Id = id;
            Name = name;
            Stations = stations;
        }
    }
}