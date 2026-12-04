/*!
 * Cities: Skylines II UI Module
 *
 * Id: DynamicProduction
 * Author: DynamicProduction
 * Version: 1.2.0
 * Dependencies:
 */
const { createElement: h, useEffect, useRef, useState } = window.React;
const { bindValue, trigger, useValue } = window["cs2/api"];
const { FloatingButton, Tooltip } = window["cs2/ui"];
const statusBinding = bindValue("DynamicProduction", "status", null);
const choices = [0, ...Array.from({ length: 17 }, (_, index) => 1 + index / 4)];
const localeBinding = bindValue("app", "activeLocale", "en-US");
const text = {
    en: {
        title: "Dynamic Production", close: "Close", closePanel: "Close Dynamic Production",
        resources: { Grain: "Grain", Vegetables: "Vegetables", Livestock: "Livestock", Cotton: "Cotton", Fish: "Fish",
            Wood: "Wood", Ore: "Ore", Coal: "Coal", Stone: "Stone", Oil: "Oil", Industry: "Industry" },
        automatic: "Auto", manual: "Manual ", suffix: "×", setting: "Multiplier", effective: "Applied", target: "Target ",
        resource: "Resource", production: "Daily output", consumption: "Daily use", table: "Resource multipliers, daily output and consumption",
        conflict: "Production Master is active. Multiplier adjustments are paused.",
        note: "Industry totals cover processed goods that are both produced and consumed in the city.",
        waiting: "Waiting for city production and consumption statistics.", qty: new Intl.NumberFormat("en-US")
    },
    ko: {
        title: "동적 생산 현황", close: "닫기", closePanel: "동적 생산 현황 닫기",
        resources: { Grain: "곡물", Vegetables: "채소", Livestock: "가축", Cotton: "면화", Fish: "생선",
            Wood: "원목", Ore: "광석", Coal: "석탄", Stone: "석재", Oil: "원유", Industry: "일반 산업" },
        automatic: "자동", manual: "수동 ", suffix: "배", setting: "배율 설정", effective: "적용 배율", target: "목표 ",
        resource: "자원", production: "일일 생산", consumption: "일일 소비", table: "자원별 적용 배율과 일일 생산·소비",
        conflict: "Production Master가 함께 로드되어 배율 조정을 중지했습니다.",
        note: "일반 산업은 도시에서 생산하고 소비하는 가공품을 합산합니다.",
        waiting: "도시의 생산·소비 통계를 기다리는 중입니다.", qty: new Intl.NumberFormat("ko-KR")
    }
};

function multiplier(value, ui) {
    return Number.isFinite(value) ? Number(value.toFixed(2)) + ui.suffix : "—";
}

function quantity(value, ui) {
    return Number.isFinite(value) ? ui.qty.format(Math.round(value)) : "—";
}

function ProductionRow({ row, expanded, setExpanded, disabled, ui }) {
    const actual = multiplier(row.effective, ui);
    const target = multiplier(row.multiplier, ui);
    const name = ui.resources[row.id] || row.id;
    const selected = row.manual ? row.multiplier : 0;
    const toggle = useRef(null);
    const selectedOption = useRef(null);
    useEffect(() => {
        if (expanded && selectedOption.current) selectedOption.current.focus();
    }, [expanded]);
    function closePicker() {
        setExpanded(null);
        if (toggle.current) toggle.current.focus();
    }
    function choose(value) {
        trigger("DynamicProduction", "setManual", row.id, value);
        closePicker();
    }
    const label = row.manual ? ui.manual + target : ui.automatic;
    return h("div", { role: "rowgroup", className: row.id === "Industry" ? "dp-industry" : "" },
      h("div", { className: "dp-row", role: "row" },
        h("span", { className: "dp-resource", role: "rowheader" }, name),
        h("span", { className: "dp-setting", role: "cell" },
            h("button", { type: "button", className: "dp-mode" + (row.manual ? " dp-manual" : ""),
                ref: toggle, disabled, "aria-label": name + " · " + ui.setting + ", " + label,
                "aria-expanded": expanded, onClick: () => setExpanded(expanded ? null : row.id) }, label)),
        h("span", { className: "dp-factor", role: "cell" }, actual,
            target !== actual && h("small", { className: "dp-target" }, ui.target + target)),
        h("span", { className: "dp-quantity", role: "cell" }, quantity(row.production, ui)),
        h("span", { className: "dp-quantity", role: "cell" }, quantity(row.consumption, ui))),
      expanded && h("div", { role: "row" }, h("div", { role: "cell", "aria-colspan": 5 },
        h("div", { className: "dp-choices", role: "group", "aria-label": name + " · " + ui.setting,
            onKeyDown: event => {
                if (event.key === "Escape") {
                    event.stopPropagation();
                    closePicker();
                    return;
                }
                const steps = { ArrowLeft: -1, ArrowRight: 1, Home: -choices.length, End: choices.length };
                if (!Object.prototype.hasOwnProperty.call(steps, event.key)) return;
                const buttons = Array.from(event.currentTarget.querySelectorAll("button"));
                const current = buttons.indexOf(event.target);
                if (current < 0 || disabled) return;
                event.preventDefault();
                event.stopPropagation();
                buttons[Math.max(0, Math.min(buttons.length - 1, current + steps[event.key]))].focus();
            } }, choices.map(value => h("button", { type: "button", key: value, disabled,
                className: "dp-choice" + (selected === value ? " dp-selected" : ""),
                ref: selected === value ? selectedOption : null,
                "aria-pressed": selected === value, onClick: () => choose(value)
            }, value === 0 ? ui.automatic : multiplier(value, ui)))))));
}

function StatusPanel({ close, ui }) {
    const status = useValue(statusBinding);
    const rows = status && status.rows || [];
    const [expandedId, setExpanded] = useState(null);
    return h("section", { className: "dp-panel", "aria-label": ui.title },
        h("div", { className: "dp-header" }, h("strong", null, ui.title),
            h("button", { type: "button", className: "dp-close", onClick: close, "aria-label": ui.closePanel }, ui.close)),
        status && status.conflict && h("div", { className: "dp-message dp-warning", role: "status" },
            ui.conflict),
        status && status.ready && rows.length > 0 ? h("div", null,
            h("div", { role: "table", "aria-label": ui.table },
                h("div", { className: "dp-row dp-headings", role: "row" },
                    h("span", { className: "dp-resource", role: "columnheader" }, ui.resource),
                    h("span", { className: "dp-setting", role: "columnheader" }, ui.setting),
                    h("span", { className: "dp-factor", role: "columnheader" }, ui.effective),
                    h("span", { className: "dp-quantity", role: "columnheader" }, ui.production),
                    h("span", { className: "dp-quantity", role: "columnheader" }, ui.consumption)),
                rows.map(row => h(ProductionRow, { row, key: row.id, ui, setExpanded,
                    expanded: expandedId === row.id, disabled: !!status.conflict }))),
            h("div", { className: "dp-note" }, ui.note))
            : !(status && status.conflict) && h("div", { className: "dp-message", role: "status" }, ui.waiting));
}

function ProductionMenu() {
    const [open, setOpen] = useState(false);
    const locale = useValue(localeBinding);
    const ui = /^ko(?:[-_]|$)/i.test(locale) ? text.ko : text.en;
    return h("div", { className: "dp-anchor" },
        h(Tooltip, { tooltip: ui.title, direction: "down" },
            h(FloatingButton, { src: "Media/Game/Icons/Production.svg", selected: open,
                "aria-label": ui.title, "aria-expanded": open, onSelect: () => setOpen(!open) })),
        open && h(StatusPanel, { ui, close: () => setOpen(false) }));
}

export default function register(registry) {
    registry.append("GameTopLeft", ProductionMenu);
}

export const hasCSS = true;
