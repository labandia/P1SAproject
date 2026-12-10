/**
 * Column definitions, process presets, and calculations.
 * No DOM access, so the same logic can run in the browser or in tests.
 */

// Defaults are copied per session (see createColumns) so edits never mutate these constants.
const COLUMN_DEFAULTS = [
    { key: 'plan', label: 'Plan Qty', target: 90000, opening: 588844, editableTarget: false, editableOpening: true },
    { key: 'FAOutput', label: 'FA output', target: 90000, opening: null, editableTarget: true, editableOpening: true },
    { key: 'RotorImpAssy', label: 'Rotor imp. assy.', target: 90000, opening: 240361, editableTarget: true, editableOpening: true },
    { key: 'impeller', label: 'Impeller', target: 90000, opening: 122600, editableTarget: true, editableOpening: true },
    { key: 'smt', label: 'SMT', target: 90000, opening: 619086, editableTarget: true, editableOpening: true },
    { key: 'pcb', label: 'PCB', target: 90000, opening: 619086, editableTarget: true, editableOpening: true },
    { key: 'winding', label: 'Winding', target: 90000, opening: 109727, editableTarget: true, editableOpening: true },
    { key: 'soldering', label: 'Soldering', target: 90000, opening: 109727, editableTarget: true, editableOpening: true },
    { key: 'moldFrame', label: 'Mold Frame', target: 82000, opening: 20459, editableTarget: true, editableOpening: true },
    { key: 'moldImpeller', label: 'Mold Impeller', target: 82000, opening: 20459, editableTarget: true, editableOpening: true },
    { key: 'moldinsulator', label: 'Mold Insulator', target: 82000, opening: 20459, editableTarget: true, editableOpening: true },
    { key: 'aluminumFrame', label: 'Aluminum Frame', target: 8000, opening: 150000, editableTarget: true, editableOpening: true },
    { key: 'frameTotal', label: 'Frame Total', target: 90000, opening: 170459, editableTarget: false, editableOpening: false, isComputed: true }
];

/** Returns a fresh, mutable copy of the column definitions. */
export function createColumns() {
    return COLUMN_DEFAULTS.map((c) => ({ ...c }));
}

export const PROCESS_PRESETS = {
    all: COLUMN_DEFAULTS.map((c) => c.key),
    winding: ['plan', 'winding', 'soldering'],
    mold: ['plan', 'impeller', 'moldImpeller', 'moldinsulator', 'moldFrame', 'aluminumFrame', 'frameTotal'],
    assembly: ['plan', 'FAOutput', 'RotorImpAssy', 'smt', 'pcb']
};

export const PROCESS_LABELS = {
    all: 'All Processes',
    winding: 'Winding & Soldering',
    mold: 'Mold & Frame',
    assembly: 'FA, Rotor & SMT/PCB'
};

/**
 * Maps database column names (dbo.ProductionDailyOutput) to sheet keys.
 * The left side is lowercased before lookup, so camelCase JSON from an API also works.
 */
const SERVER_FIELD_MAP = {
    planqty: 'plan',
    faoutput: 'FAOutput',
    rotorimpassy: 'RotorImpAssy',
    impeller: 'impeller',
    smt: 'smt',
    pcb: 'pcb',
    winding: 'winding',
    soldering: 'soldering',
    moldinsulator: 'moldinsulator',
    moldframe: 'moldFrame',
    moldimpeller: 'moldImpeller',   // verify this column exists in dbo.ProductionDailyOutput
    aluminumframe: 'aluminumFrame'
};

/** Reverse of SERVER_FIELD_MAP: sheet key -> database column name. */
export const SHEET_TO_DB = Object.fromEntries(
    Object.entries(SERVER_FIELD_MAP).map(([db, sheet]) => [sheet, db])
);

/**
 * Converts raw input text to a number, or null when empty.
 * Null matters: an empty cell means "no data", not zero.
 */
export function parseValue(raw) {
    const s = String(raw).trim();
    return s === '' ? null : Number(s);
}

export function applyRecords(rows, records) {
    const byDate = new Map();

    records.forEach((rec) => {
        // Lowercase every key so PascalCase (MVC JsonResult) and camelCase (Web API) both work.
        const normalized = {};
        Object.keys(rec).forEach((k) => { normalized[k.toLowerCase()] = rec[k]; });

        // Take only the date part. A server may send "2026-12-01T00:00:00".
        const iso = String(normalized.productiondate || '').slice(0, 10);
        if (iso) byDate.set(iso, normalized);
    });

    rows.forEach((row) => {
        const rec = byDate.get(row.isoDate);
        if (!rec) return;

        Object.keys(SERVER_FIELD_MAP).forEach((serverKey) => {
            const value = rec[serverKey];
            if (value !== undefined) row[SERVER_FIELD_MAP[serverKey]] = value;
        });
    });
}

/** Frame Total = Mold Frame + Aluminum Frame, the same formula as the SQL computed column. */
export function getCellValue(row, key) {
    if (key === 'frameTotal') {
        return (Number(row.moldFrame) || 0) + (Number(row.aluminumFrame) || 0);
    }
    return row[key] ?? null;
}

/** Opening Frame Total uses the same formula applied to the opening inventory values. */
export function getOpeningFrameTotal(cols) {
    const opening = (key) => Number(cols.find((c) => c.key === key)?.opening) || 0;
    return opening('moldFrame') + opening('aluminumFrame');
}

/** True when a value meets the column's daily target. */
export function isHit(val, col) {
    return val !== null && val !== '' && Number(val) >= (Number(col.target) || 0);
}

/**
 * Totals, daily average, and achievement rate for each column.
 *
 * @param {Array<Object>} rows
 * @param {Array<Object>} cols     visible columns
 * @param {number} workDays        used for the monthly target
 */
export function computeStats(rows, cols, workDays) {
    return cols.map((col) => {
        let total = 0;
        let activeDays = 0;

        rows.forEach((row) => {
            const val = getCellValue(row, col.key);
            if (val === null || val === undefined || val === '') return;

            const num = Number(val);
            if (Number.isNaN(num)) return;

            // Frame Total only counts days where at least one frame value was entered.
            if (col.key === 'frameTotal' && row.moldFrame == null && row.aluminumFrame == null) return;

            total += num;
            if (num > 0) activeDays += 1;
        });

        const ave = activeDays > 0 ? Math.round(total / activeDays) : 0;
        const monthlyTarget = (Number(col.target) || 0) * workDays;
        const ach = monthlyTarget > 0 ? Math.round((total / monthlyTarget) * 100) : 0;

        return { key: col.key, total, ave, ach };
    });
}