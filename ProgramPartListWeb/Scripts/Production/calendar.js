/**
 * Calendar helpers. Pure functions with no DOM access, so they are easy to unit test.
 */

export const DAY_NAMES = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
export const MONTH_NAMES = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun',
    'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

export const pad2 = (n) => String(n).padStart(2, '0');

/**
 * @param {number} year
 * @param {number} month  1-12
 * @returns {number} number of days in that month
 */
export function daysInMonth(year, month) {
    // Day 0 of the next month is the last day of this month.
    return new Date(year, month, 0).getDate();
}

/** Builds a "YYYY-MM-DD" key. Used to match saved records to sheet rows. */
export function toIsoDate(year, month, day) {
    return `${year}-${pad2(month)}-${pad2(day)}`;
}


/**
 * Creates one empty row per calendar day of the month.
 * Keys match the column keys in productionSheetModel.js, so the same objects
 * can be rendered and summed directly.
 *
 * @returns {Array<Object>}
 */
export function generateMonthRows(year, month) {
    const count = daysInMonth(year, month);
    const rows = [];

    for (let day = 1; day <= count; day++) {
        // new Date(y, m, d) uses local time, so getDay() returns the weekday the user expects.
        const weekday = new Date(year, month - 1, day).getDay();

        rows.push({
            isoDate: toIsoDate(year, month, day),
            dayOfMonth: day,
            day: DAY_NAMES[weekday],
            date: `${pad2(day)}-${MONTH_NAMES[month - 1]}`,   // e.g. "09-Dec", same format as before
            isSunday: weekday === 0,

            plan: null,
            fa: null,
            rotor: null,
            impeller: null,
            smt: null,
            pcb: null,
            winding: null,
            soldering: null,
            insulator: null,
            moldFrame: null,
            aluFrame: null
        });
    }

    return rows;
}