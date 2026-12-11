/**
 * Data sources for the sheet. The controller only calls load(year, month),
 * so you can switch between sample data and the API without changing the controller.
 */

// Sample December 2026 actuals. Field names match dbo.ProductionDailyOutput.
// Days with no entry stay blank.
const SAMPLE_RECORDS = [
    {
        productionDate: '2026-12-01',
        PlanQty: 84434,
        FAOutput: 85775,
        RotorImpAssy: 80736,
        Impeller: 101477,
        SMT: 86213,
        PCB: 85567,
        Winding: 84160,
        Soldering: 75718,
        Moldinsulator: 103658,
        MoldFrame: 75435,
        AluminumFrame: 8780
    },
    { productionDate: '2026-12-02', PlanQty: 83308, FAOutput: 82678, RotorImpAssy: 81849, Impeller: 87229, SMT: 101541, PCB: 88056, Winding: 80020, Soldering: 90666, Moldinsulator: 104185, MoldFrame: 83871, AluminumFrame: 9427 },
    { productionDate: '2026-12-03', PlanQty: 63925, FAOutput: 83911, RotorImpAssy: 82978, Impeller: 76824, SMT: 87186, PCB: 85698, Winding: 80555, Soldering: 86785, Moldinsulator: 97160, MoldFrame: 74532, AluminumFrame: 9678 },
    { productionDate: '2026-12-04', PlanQty: 88456, FAOutput: 86938, RotorImpAssy: 85401, Impeller: 87738, SMT: 90877, PCB: 85265, Winding: 80550, Soldering: 81234, Moldinsulator: 123122, MoldFrame: 77951, AluminumFrame: 11894 },
    { productionDate: '2026-12-05', PlanQty: 87467, FAOutput: 85326, RotorImpAssy: 90035, Impeller: 80420, SMT: 91587, PCB: 90094, Winding: 80854, Soldering: 80973, Moldinsulator: 139902, MoldFrame: 88827, AluminumFrame: 10301 },
    { productionDate: '2026-12-06', FAOutput: 84064, RotorImpAssy: 90431, Impeller: 76517, SMT: 74044, PCB: 85993, Winding: 80959, Soldering: 80954, Moldinsulator: 101524, MoldFrame: 70891 },
    { productionDate: '2026-12-07', PlanQty: 182967, FAOutput: 83724, RotorImpAssy: 92582, Impeller: 95984, SMT: 106675, PCB: 88221, Winding: 86383, Soldering: 85529, Moldinsulator: 118425, MoldFrame: 82509, AluminumFrame: 11153 },
    { productionDate: '2026-12-08', PlanQty: 164372, FAOutput: 82156, RotorImpAssy: 90627, Impeller: 121927, SMT: 91623, PCB: 90267, Winding: 90775, Soldering: 87212, Moldinsulator: 93918, MoldFrame: 86550, AluminumFrame: 9784 },
    { productionDate: '2026-12-09', PlanQty: 90115 },
    { productionDate: '2026-12-10', PlanQty: 104584 },
    { productionDate: '2026-12-11', PlanQty: 102636 },
    { productionDate: '2026-12-14', PlanQty: 193918 },
    { productionDate: '2026-12-15', PlanQty: 127548 },
    { productionDate: '2026-12-16', PlanQty: 86054 },
    { productionDate: '2026-12-17', PlanQty: 51388 },
    { productionDate: '2026-12-18', PlanQty: 71592 },
    { productionDate: '2026-12-19', PlanQty: 4030 },
    { productionDate: '2026-12-21', PlanQty: 30599 },
    { productionDate: '2026-12-22', PlanQty: 42193 },
    { productionDate: '2026-12-23', PlanQty: 28814 }
];

/** Values applied by the "Fill sample" button (sheet keys, not database names). */
export const SAMPLE_FILL_9TH = {
    fa: 88400, rotor: 91200, impeller: 94500, smt: 92100, pcb: 90400,
    winding: 91240, soldering: 88950, insulator: 108500, moldFrame: 84120, aluFrame: 9200
};

/** Serves the built-in sample records. Filters by the requested month. */
export function createSampleDataSource() {
    return {
        async load(year, month) {
            const prefix = `${year}-${String(month).padStart(2, '0')}-`;
            return SAMPLE_RECORDS.filter((r) => r.productionDate.startsWith(prefix));
        }
    };
}

/**
 * Loads records from the MVC action (see the server snippet below).
 * Throws on HTTP errors so the controller can show a message.
 */
export function createApiDataSource(url) {
    return {
        async load(year, month) {
            const response = await fetch(
                `${url}?year=${year}&month=${month}`,
                {
                    method: 'GET',
                    credentials: 'same-origin',
                    headers: {
                        'Accept': 'application/json'
                    }
                }
            );

            const result = await response.json();

            if (!response.ok || result.success !== true) {
                throw new Error(
                    result.message || `HTTP ${response.status}`
                );
            }

            return result;
        }
    };
}