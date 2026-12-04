/*!
 * Cities: Skylines II UI Module
 *
 * Id: DynamicProduction
 * Author: DynamicProduction
 * Version: 1.1.0
 * Dependencies:
 */
const { createElement: h, useEffect, useRef, useState } = window.React;
const { bindValue, trigger, useValue } = window["cs2/api"];
const { FloatingButton, Tooltip } = window["cs2/ui"];
const statusBinding = bindValue("DynamicProduction", "status", null);
const choices = [0, ...Array.from({ length: 17 }, (_, index) => 1 + index / 4)];
const resourceNames = {
    Grain: "곡물", Vegetables: "채소", Livestock: "가축", Cotton: "면화", Fish: "생선",
    Wood: "원목", Ore: "광석", Coal: "석탄", Stone: "석재", Oil: "원유", Industry: "일반 산업"
};

function multiplier(value) {
    return Number.isFinite(value) ? Number(value.toFixed(2)) + "배" : "—";
}

function quantity(value) {
    return Number.isFinite(value) ? Math.round(value).toLocaleString("ko-KR") : "—";
}

function ProductionRow({ row, expanded, setExpanded, disabled }) {
    const actual = multiplier(row.effective);
    const target = multiplier(row.multiplier);
    const name = resourceNames[row.id] || row.id;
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
    const label = row.manual ? "수동 " + target : "자동";
    return h("div", { role: "rowgroup", className: row.id === "Industry" ? "dp-industry" : "" },
      h("div", { className: "dp-row", role: "row" },
        h("span", { className: "dp-resource", role: "rowheader" }, name),
        h("span", { className: "dp-setting", role: "cell" },
            h("button", { type: "button", className: "dp-mode" + (row.manual ? " dp-manual" : ""),
                ref: toggle, disabled, "aria-label": name + " 배율 설정, " + label,
                "aria-expanded": expanded, onClick: () => setExpanded(expanded ? null : row.id) }, label)),
        h("span", { className: "dp-factor", role: "cell" }, actual,
            target !== actual && h("small", { className: "dp-target" }, "목표 " + target)),
        h("span", { className: "dp-quantity", role: "cell" }, quantity(row.production)),
        h("span", { className: "dp-quantity", role: "cell" }, quantity(row.consumption))),
      expanded && h("div", { role: "row" }, h("div", { role: "cell", "aria-colspan": 5 },
        h("div", { className: "dp-choices", role: "group", "aria-label": name + " 생산 배율",
            onKeyDown: event => {
                if (event.key === "Escape") {
                    event.stopPropagation();
                    closePicker();
                }
            } }, choices.map(value => h("button", { type: "button", key: value, disabled,
                className: "dp-choice" + (selected === value ? " dp-selected" : ""),
                ref: selected === value ? selectedOption : null,
                "aria-pressed": selected === value, onClick: () => choose(value)
            }, value === 0 ? "자동" : multiplier(value)))))));
}

function StatusPanel({ close }) {
    const status = useValue(statusBinding);
    const rows = status && status.rows || [];
    const [expandedId, setExpanded] = useState(null);
    return h("section", { className: "dp-panel", "aria-label": "동적 생산 현황" },
        h("div", { className: "dp-header" }, h("strong", null, "동적 생산 현황"),
            h("button", { type: "button", className: "dp-close", onClick: close, "aria-label": "동적 생산 현황 닫기" }, "닫기")),
        status && status.conflict && h("div", { className: "dp-message dp-warning", role: "status" },
            "Production Master가 함께 로드되어 배율 조정을 중지했습니다."),
        status && status.ready && rows.length > 0 ? h("div", null,
            h("div", { role: "table", "aria-label": "자원별 적용 배율과 일일 생산·소비" },
                h("div", { className: "dp-row dp-headings", role: "row" },
                    h("span", { className: "dp-resource", role: "columnheader" }, "자원"),
                    h("span", { className: "dp-setting", role: "columnheader" }, "배율 설정"),
                    h("span", { className: "dp-factor", role: "columnheader" }, "적용 배율"),
                    h("span", { className: "dp-quantity", role: "columnheader" }, "일일 생산"),
                    h("span", { className: "dp-quantity", role: "columnheader" }, "일일 소비")),
                rows.map(row => h(ProductionRow, { row, key: row.id, setExpanded,
                    expanded: expandedId === row.id, disabled: !!status.conflict }))),
            h("div", { className: "dp-note" }, "일반 산업은 도시에서 생산하고 소비하는 가공품을 합산합니다."))
            : !(status && status.conflict) && h("div", { className: "dp-message", role: "status" }, "도시의 생산·소비 통계를 기다리는 중입니다."));
}

function ProductionMenu() {
    const [open, setOpen] = useState(false);
    return h("div", { className: "dp-anchor" },
        h(Tooltip, { tooltip: "Dynamic Production · 동적 생산 현황", direction: "down" },
            h(FloatingButton, { src: "Media/Game/Icons/Production.svg", selected: open,
                "aria-label": "동적 생산 현황", "aria-expanded": open, onSelect: () => setOpen(!open) })),
        open && h(StatusPanel, { close: () => setOpen(false) }));
}

export default function register(registry) {
    registry.append("GameTopLeft", ProductionMenu);
}

export const hasCSS = true;
