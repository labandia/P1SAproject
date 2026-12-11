import {
    createColumns,
    PROCESS_PRESETS,
    PROCESS_LABELS,
    computeStats,
    getCellValue,
    getOpeningFrameTotal,
    isHit,
    parseValue,
    applyRecords
} from './productionSheetModel.js';
import { generateMonthRows, MONTH_NAMES, pad2 } from './calendar.js';


const fmt = (n) =>
    n === null || n === undefined || Number.isNaN(n) ? '' : Math.round(n).toLocaleString('en-US');

/**
 * Controls the production sheet: state, rendering, and user events.
 * The page only needs to create one instance and call start().
 */
export class ProductionSheetController {
    /**
     * @param {Object}   options
     * @param {HTMLElement} options.root          element that contains the sheet markup
     * @param {{load: (year:number, month:number) => Promise<Array>}} options.dataSource
     * @param {number|null} [options.workDays]    fixed work-day count; null counts non-Sunday days
     * @param {Object|null} [options.fillSample]  values for the "Fill sample" button
     * @param {number}   [options.fillDay=9]      day of month the sample button fills
     * @param {Date}     [options.initialDate]    month to show first (defaults to today)
     */
    constructor({
        root,
        dataSource,
        updateUrl,
        workDays = null,
        fillSample = null,
        fillDay = 9,
        initialDate = new Date()
    }) {
        this.root = root;
        this.dataSource = dataSource;
        this.workDaysOverride = workDays;
        this.fillSample = fillSample;
        this.fillDay = fillDay;
        this.updateUrl = updateUrl;

        this.year = initialDate.getFullYear();
        this.month = initialDate.getMonth() + 1;

        this.cols = createColumns();
        this.rows = [];
        this.visibleKeys = new Set(PROCESS_PRESETS.all);
        this.activeProcess = 'all';

        // Incremented on each load so a slow response for an old month cannot overwrite the current one.
        this.loadToken = 0;

        this.el = this.queryElements();
    }

    /* ---------- Lifecycle ---------- */

    async start() {
        // this.initTheme();
        this.bindEvents();
        this.el.monthPicker.value = `${this.year}-${pad2(this.month)}`;
        this.updateTabs();
        await this.loadMonth();
    }

    queryElements() {
        const q = (selector) => this.root.querySelector(selector);

        return {
            table: q('#prod-sheet'),
            head: q('#sheet-head'),
            body: q('#sheet-body'),
            tabs: q('#tabs'),
            status: q('#live-status'),
            badge: q('#work-days-badge'),
            monthPicker: q('#month-picker'),
            colBtn: q('#col-filter-btn'),
            colLabel: q('#col-filter-label'),
            colMenu: q('#col-filter-menu'),
            colList: q('#col-checkbox-list'),
            fillBtn: q('#btn-fill'),
            resetBtn: q('#btn-reset'),
            exportBtn: q('#btn-export'),
            printBtn: q('#btn-print')
        };
    }

    bindEvents() {
        const el = this.el;

        // Cell editing. Delegated to the table so rows added later need no extra wiring.
        el.table.addEventListener('input', (e) => this.onCellInput(e));
        el.table.addEventListener('change', (e) => this.onCellChange(e));
        el.table.addEventListener('keydown', (e) => this.onCellKeyDown(e));

        // Process tabs
        el.tabs.addEventListener('click', (e) => {
            const btn = e.target.closest('[data-process]');
            if (btn) this.selectProcess(btn.dataset.process);
        });

        // Column menu
        el.colBtn.addEventListener('click', () => this.toggleColumnMenu());
        el.colMenu.addEventListener('click', (e) => {
            const btn = e.target.closest('[data-all]');
            if (btn) this.setAllColumns(btn.dataset.all === 'true');
        });
        el.colList.addEventListener('change', (e) => {
            if (e.target.dataset.toggle) this.toggleColumn(e.target.dataset.toggle, e.target.checked);
        });
        document.addEventListener('click', (e) => this.onDocumentClick(e));
        document.addEventListener('keydown', (e) => {
            if (e.key === 'Escape' && !el.colMenu.hidden) {
                this.closeColumnMenu();
                el.colBtn.focus();
            }
        });

        // Month, actions, theme
        el.monthPicker.addEventListener('change', (e) => this.onMonthChange(e.target.value));
        el.fillBtn.addEventListener('click', () => this.fillSampleDay());
        el.resetBtn.addEventListener('click', () => this.reset());
        el.exportBtn.addEventListener('click', () => this.exportCsv());
        el.printBtn.addEventListener('click', () => window.print());
        // el.themeBtn.addEventListener('click', () => this.toggleTheme());
    }

    /* ---------- Data ---------- */



    async loadMonth() {
        const token = ++this.loadToken;
        const label = this.monthLabel();

        this.setStatus(`Loading ${label}…`);

        let records = [];
        let required = null;
        let error = null;

        try {
            const result = await this.dataSource.load(
                this.year,
                this.month
            );

            if (!result || result.success !== true) {
                throw new Error(result?.message || 'Unable to load data.');
            }

            records = result.records || [];
            required = result.required || null;

        } catch (err) {
            error = err;
        }

        // Ignore outdated requests
        if (token !== this.loadToken) return;

        this.rows = generateMonthRows(this.year, this.month);

        if (!error) {
            // Section 1: Monthly summary (ProductionDailyRequired)
            this.applyMonthlyRequired(required);

            // Section 2: Daily production records (ProductionDailyOutput)
            console.log(records);
            applyRecords(this.rows, records);
        }

        this.render();

        if (error) {
            console.error(error);
            this.setStatus(`Could not load ${label}: ${error.message}`);
        } else {
            const withData = this.rows.filter(
                r => this.hasData(r)
            ).length;

            this.setStatus(
                `${label}: ${this.rows.length} days, ${withData} with data`
            );
        }
    }


    applyMonthlyRequired(required) {
        if (!required) return;

        const mapping = {
            plan: {
                target: 'DailyTargetPlanQty',
                opening: 'OpeningInventoryPlanQty'
            },
            FAOutput: {
                target: 'DailyTargetFAOutput',
                opening: 'OpeningInventoryFAOutput'
            },
            RotorImpAssy: {
                target: 'DailyTargetRotorImpAssy',
                opening: 'OpeningInventoryRotorImpAssy'
            },
            impeller: {
                target: 'DailyTargetImpeller',
                opening: 'OpeningInventoryImpeller'
            },
            smt: {
                target: 'DailyTargetSMT',
                opening: 'OpeningInventorySMT'
            },
            pcb: {
                target: 'DailyTargetPCB',
                opening: 'OpeningInventoryPCB'
            },
            winding: {
                target: 'DailyTargetWinding',
                opening: 'OpeningInventoryWinding'
            },
            soldering: {
                target: 'DailyTargetSoldering',
                opening: 'OpeningInventorySoldering'
            },
            moldFrame: {
                target: 'DailyTargetMoldFrame',
                opening: 'OpeningInventoryMoldFrame'
            },
            moldImpeller: {
                target: 'DailyTargetMoldImpeller',
                opening: 'OpeningInventoryMoldImpeller'
            },
            moldInsulator: {
                target: 'DailyTargetMoldInsulator',
                opening: 'OpeningInventoryMoldInsulator'
            },
            aluminumFrame: {
                target: 'DailyTargetAluminumFrame',
                opening: 'OpeningInventoryAluminumFrame'
            }
        };

        Object.entries(mapping).forEach(([key, fields]) => {
            const col = this.colByKey(key);
            if (!col) return;

            const target = required[fields.target];
            const opening = required[fields.opening];

            col.target = target ?? 0;
            col.opening = opening ?? 0;
        });
    }



    async onMonthChange(value) {
        const [year, month] = value.split('-').map(Number);
        if (!year || !month) return;
        this.year = year;
        this.month = month;
        await this.loadMonth();
    }

    async reset() {
        if (!confirm(`Reset ${this.monthLabel()} to saved data and default targets?`)) return;
        this.cols = createColumns();
        this.visibleKeys = new Set(PROCESS_PRESETS.all);
        this.activeProcess = 'all';
        this.updateTabs();
        await this.loadMonth();
    }

    fillSampleDay() {
        if (!this.fillSample) {
            this.setStatus('No sample data configured');
            return;
        }
        const row = this.rows.find((r) => r.dayOfMonth === this.fillDay);
        if (!row) return;

        Object.assign(row, this.fillSample);
        this.render();
        this.setStatus(`Filled ${pad2(this.fillDay)}-${MONTH_NAMES[this.month - 1]} with sample actuals`);
    }

    hasData(row) {
        return this.cols.some((c) => !c.isComputed && row[c.key] !== null && row[c.key] !== undefined);
    }

    getWorkDays() {
        // Default: count the non-Sunday days in the month.
        return this.workDaysOverride ?? this.rows.filter((r) => !r.isSunday).length;
    }

    /* ---------- Rendering ---------- */

    render() {
        this.buildTable();
        this.buildColumnMenu();
    }

    // Rebuilds the table structure. Called only when columns, process, or month change,
    // so typing never loses focus.
    buildTable() {
        const visible = this.visibleCols();
        this.el.head.innerHTML = this.headTemplate(visible);
        this.el.body.innerHTML = this.bodyTemplate(visible);
        this.refreshAll();
    }

    // Updates numbers and highlight classes in place without rebuilding inputs.
    refreshAll() {
        const visible = this.visibleCols();
        const workDays = this.getWorkDays();

        if (this.el.badge) {
            this.el.badge.textContent = `${workDays} Work Days • Live Auto-Calc`;
        }

        computeStats(this.rows, visible, workDays).forEach((s) => {
            this.setStat('ach', s.key, `${s.ach}%`, s.ach >= 100);
            this.setStat('ave', s.key, fmt(s.ave));
            this.setStat('total', s.key, fmt(s.total));
        });

        this.el.table.querySelectorAll('[data-stat="openFrame"]').forEach((el) => {
            el.textContent = fmt(getOpeningFrameTotal(this.cols));
        });

        this.el.table.querySelectorAll('input[data-kind="day"]').forEach((input) => {
            const col = this.colByKey(input.dataset.col);
            const val = this.rows[Number(input.dataset.row)][col.key];
            input.classList.toggle('hit', isHit(val, col));
        });

        this.el.table.querySelectorAll('[data-computed="frameTotal"]').forEach((td) => {
            const val = getCellValue(this.rows[Number(td.dataset.row)], 'frameTotal');
            td.textContent = val > 0 ? fmt(val) : '0';
            td.classList.toggle('hit', isHit(val, this.colByKey('frameTotal')));
        });
    }

    setStat(stat, key, text, hit = false) {
        const el = this.el.table.querySelector(`[data-stat="${stat}"][data-col="${key}"]`);
        if (!el) return;
        el.textContent = text;
        el.classList.toggle('hit', hit);
    }

    headTemplate(visible) {
        const labelCell = (text, cls = '') =>
            `<th scope="row" colspan="2" class="sticky-label label-cell ${cls}">${text}</th>`;

        return `
      <tr class="row-ach">
        ${labelCell('Achievement Rate%')}
        ${visible.map((c) => `<td class="num strong" data-stat="ach" data-col="${c.key}"></td>`).join('')}
      </tr>
      <tr class="row-ave">
        ${labelCell('Ave. output / day', 'muted')}
        ${visible.map((c) => `<td class="num" data-stat="ave" data-col="${c.key}"></td>`).join('')}
      </tr>
      <tr class="row-target">
        ${labelCell('Daily Target', 'primary-text')}
        ${visible.map((c) => `
          <td class="cell-input">
            ${c.editableTarget
                ? `<input type="number" inputmode="numeric" min="0" class="cell-field solid"
                   data-kind="target" data-col="${c.key}" value="${c.target ?? ''}"
                   aria-label="${c.label} Daily Target" />`
                : `<span class="num static primary-text">${fmt(c.target)}</span>`}
          </td>`).join('')}
      </tr>
      <tr class="row-total">
        ${labelCell('Total Output')}
        ${visible.map((c) => `<td class="num strong" data-stat="total" data-col="${c.key}"></td>`).join('')}
      </tr>
      <tr class="row-opening">
        ${labelCell('Opening Inventory', 'muted')}
        ${visible.map((c) => `
          <td class="cell-input">
            ${c.editableOpening
                        ? `<input type="number" inputmode="numeric" min="0" placeholder="—" class="cell-field solid"
                   data-kind="opening" data-col="${c.key}" value="${c.opening ?? ''}"
                   aria-label="${c.label} Opening Inventory" />`
                        : `<span class="num static" data-stat="openFrame" data-col="${c.key}">${fmt(getOpeningFrameTotal(this.cols))}</span>`}
          </td>`).join('')}
      </tr>
      <tr class="row-headers">
        <th scope="col" class="sticky-day" style="text-align:left;">Day</th>
        <th scope="col" class="sticky-date" style="text-align:left;">Date</th>
        ${visible.map((c) => `<th scope="col" class="num-head">${c.label}</th>`).join('')}
      </tr>
    `;
    }

    bodyTemplate(visible) {
        return this.rows.map((row, r) => `
      <tr class="${row.isSunday ? 'is-sun' : ''}">
        <td class="sticky-day day-cell">${row.day}</td>
        <td class="sticky-date date-cell">${row.date}</td>
        ${visible.map((c) => c.isComputed
            ? `<td class="num" data-computed="frameTotal" data-row="${r}"></td>`
            : `<td class="cell-input">
               <input type="number" inputmode="numeric" min="0" placeholder="—" class="cell-field"
                 data-kind="day" data-row="${r}" data-col="${c.key}"
                 value="${row[c.key] ?? ''}" aria-label="${row.date} ${c.label}" />
             </td>`
        ).join('')}
      </tr>`).join('');
    }

    buildColumnMenu() {
        this.el.colList.innerHTML = this.cols.map((c) => `
      <label class="check-row">
        <input type="checkbox" data-toggle="${c.key}" ${this.visibleKeys.has(c.key) ? 'checked' : ''} />
        <span>${c.label}</span>
      </label>`).join('');
        this.el.colLabel.textContent = `Columns (${this.visibleKeys.size} / ${this.cols.length})`;
    }

    updateTabs() {
        this.el.tabs.querySelectorAll('[data-process]').forEach((btn) => {
            btn.setAttribute('aria-selected', String(btn.dataset.process === this.activeProcess));
        });
    }

    /* ---------- Columns and processes ---------- */

    selectProcess(key) {
        this.activeProcess = key;
        this.visibleKeys = new Set(PROCESS_PRESETS[key]);
        this.updateTabs();
        this.render();
        this.setStatus(`Switched to ${PROCESS_LABELS[key]} table (${this.visibleKeys.size} cols)`);
    }

    toggleColumn(key, show) {
        if (show) {
            this.visibleKeys.add(key);
        } else {
            if (this.visibleKeys.size === 1) {
                this.setStatus('At least one column must stay visible');
                this.buildColumnMenu();   // restores the checkbox the user just unchecked
                return;
            }
            this.visibleKeys.delete(key);
        }
        this.afterColumnChange();
    }

    setAllColumns(showAll) {
        this.visibleKeys = showAll
            ? new Set(this.cols.map((c) => c.key))
            : new Set(['plan']);
        this.afterColumnChange();
    }

    afterColumnChange() {
        // A custom selection no longer matches any preset tab.
        this.activeProcess = null;
        this.updateTabs();
        this.render();
        this.setStatus(`Showing ${this.visibleKeys.size} of ${this.cols.length} columns`);
    }

    visibleCols() {
        return this.cols.filter((c) => this.visibleKeys.has(c.key));
    }

    colByKey(key) {
        return this.cols.find((c) => c.key === key);
    }

    /* ---------- Column menu ---------- */

    toggleColumnMenu(force) {
        const open = force ?? this.el.colMenu.hidden;
        this.el.colMenu.hidden = !open;
        this.el.colBtn.setAttribute('aria-expanded', String(open));
    }

    closeColumnMenu() {
        this.toggleColumnMenu(false);
    }

    onDocumentClick(e) {
        if (this.el.colMenu.hidden) return;
        // composedPath is read before any re-render can detach the clicked element.
        const path = e.composedPath();
        if (path.includes(this.el.colMenu) || path.includes(this.el.colBtn)) return;
        this.closeColumnMenu();
    }

    /* ---------- Cell events ---------- */

    onCellInput(e) {
        const t = e.target;
        if (!(t instanceof HTMLInputElement)) return;

        const value = parseValue(t.value);
        if (t.dataset.kind === 'day') {
            this.rows[Number(t.dataset.row)][t.dataset.col] = value;
        } else if (t.dataset.kind === 'target') {
            this.colByKey(t.dataset.col).target = value ?? 0;
        } else if (t.dataset.kind === 'opening') {
            this.colByKey(t.dataset.col).opening = value ?? 0;
        }

        this.refreshAll();
    }

    

    async onCellChange(e) {
        const t = e.target;

        if (!(t instanceof HTMLInputElement)) return;

        const col = this.colByKey(t.dataset.col);
        if (!col) return;

        if (t.dataset.kind === 'day') {

            const row = this.rows[Number(t.dataset.row)];
            if (!row) return;

            const payload = {
                productionDate:
                    `${this.year}-${pad2(this.month)}-${pad2(row.dayOfMonth)}`,

                column: t.dataset.col,

                value: t.value.trim() === ''
                    ? null
                    : Number(t.value)
            };

            console.log('Saving:', payload);

            try {
                this.setStatus(`Saving ${row.date} · ${col.label}...`);
                console.log('Update URL:', this.updateUrl);

                const response = await fetch(this.updateUrl, {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'Accept': 'application/json'
                    },
                    credentials: 'same-origin',
                    body: JSON.stringify(payload)
                });

                const responseText = await response.text();

                console.log('========== UPDATE DEBUG ==========');
                console.log('Update URL:', this.updateUrl);
                console.log('HTTP Status:', response.status);
                console.log('Response URL:', response.url);
                console.log('Content Type:', response.headers.get('content-type'));
                console.log('Response Body:', responseText);
                console.log('==================================');

                let result;

                try {
                    result = JSON.parse(responseText);
                } catch (err) {
                    throw new Error(
                        `Invalid server response. HTTP ${response.status}. ` +
                        `Check the Network response for the actual error.`
                    );
                }

                if (!response.ok || result.success !== true) {
                    throw new Error(result.message || `HTTP ${response.status}`);
                }

                this.setStatus(`Saved ${row.date} · ${col.label}`);

            } catch (error) {
                console.error('Update failed:', error);

                this.setStatus(`Failed to save: ${error.message}`);
            }

        } else if (t.dataset.kind === 'target') {
            this.setStatus(`Updated ${col.label} daily target`);

        } else if (t.dataset.kind === 'opening') {
            this.setStatus(`Updated ${col.label} opening inventory`);
        }
    }



    // Enter / ↓ moves down the column, ↑ moves up.
    onCellKeyDown(e) {
        const t = e.target;
        if (!(t instanceof HTMLInputElement)) return;

        let step = 0;
        if (e.key === 'Enter' || e.key === 'ArrowDown') step = 1;
        else if (e.key === 'ArrowUp') step = -1;
        if (!step) return;

        e.preventDefault();
        const column = [...this.el.table.querySelectorAll(`input[data-col="${t.dataset.col}"]`)];
        const next = column[column.indexOf(t) + step];
        if (next) {
            next.focus();
            next.select();
        }
    }

    /* ---------- Export, theme, helpers ---------- */

    exportCsv() {
        const list = this.visibleCols();
        const workDays = this.getWorkDays();

        const esc = (v) => {
            const s = v === null || v === undefined ? '' : String(v);
            return /[",\r\n]/.test(s) ? `"${s.replace(/"/g, '""')}"` : s;
        };

        const lines = [];
        lines.push(['Day', 'Date', ...list.map((c) => c.label)].map(esc).join(','));

        this.rows.forEach((row) => {
            const values = list.map((c) =>
                c.isComputed ? Math.round(getCellValue(row, c.key)) : (row[c.key] ?? '')
            );
            lines.push([row.day, row.date, ...values].map(esc).join(','));
        });

        const stats = computeStats(this.rows, list, workDays);
        lines.push('');
        lines.push(['Summary', 'Achievement Rate%', ...stats.map((s) => `${s.ach}%`)].map(esc).join(','));
        lines.push(['Summary', 'Ave. output / day', ...stats.map((s) => s.ave)].map(esc).join(','));
        lines.push(['Summary', 'Total Output', ...stats.map((s) => Math.round(s.total))].map(esc).join(','));
        lines.push(['Summary', 'Daily Target', ...list.map((c) => c.target ?? '')].map(esc).join(','));
        // lines.push(['Summary', 'Opening Inventory', ...list.map((c) =>
        //     c.isComputed ? getOpeningFrameTotal(this.cols) : (c.opening ?? '')
        // )].map(esc).join(','));

        const blob = new Blob(['\uFEFF' + lines.join('\r\n')], { type: 'text/csv;charset=utf-8' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `production-sheet-${this.year}-${pad2(this.month)}.csv`;
        a.click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
        this.setStatus('Exported CSV');
    }

    // initTheme() {
    //     this.themeMq = window.matchMedia('(prefers-color-scheme: dark)');
    //     this.applyTheme(this.themeMq.matches ? 'dark' : 'light');
    //     this.themeMq.addEventListener('change', (e) => this.applyTheme(e.matches ? 'dark' : 'light'));
    // }

    // applyTheme(theme) {
    //     document.documentElement.dataset.theme = theme;
    //     const dark = theme === 'dark';
    //     this.el.themeBtn.querySelector('.material-symbols-outlined').textContent = dark ? 'light_mode' : 'dark_mode';
    //     this.el.themeBtn.setAttribute('aria-label', dark ? 'Switch to light theme' : 'Switch to dark theme');
    // }

    // toggleTheme() {
    //     this.applyTheme(document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark');
    // }

    monthLabel() {
        return `${MONTH_NAMES[this.month - 1]} ${this.year}`;
    }

    setStatus(message) {
        this.el.status.textContent = message;
    }
}