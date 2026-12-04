import assert from "node:assert/strict";

const status = { ready: true, conflict: false, rows: [
    { id: "Coal", multiplier: 2, effective: 2, manual: true, production: 1234, consumption: 2345 }
] };
const values = { "DynamicProduction.status": status, "app.activeLocale": "ko-KR" };
const sent = [];
globalThis.window = {
    React: {
        createElement: (type, props, ...children) => ({ type, props, children }),
        useState: initial => [initial === false ? true : initial, () => {}],
        useRef: () => ({ current: null }), useEffect: () => {}
    },
    "cs2/api": {
        bindValue: (group, key, fallback) => ({ key: group + "." + key, fallback }),
        useValue: binding => values[binding.key] ?? binding.fallback,
        trigger: (...args) => sent.push(args)
    },
    "cs2/ui": { Tooltip: "Tooltip", FloatingButton: "FloatingButton" }
};
const { default: register } = await import("./DynamicProduction.mjs");
let menu;
register({ append: (mount, component) => { assert.equal(mount, "GameTopLeft"); menu = component; } });
function flatten(element) {
    if (Array.isArray(element)) return element.flatMap(flatten);
    return element && typeof element === "object" ? [element, ...flatten(element.children)] : [element];
}
for (const [locale, title, coal, label] of [
    ["ko-KR", "동적 생산 현황", "석탄", "수동 2배"],
    ["en-US", "Dynamic Production", "Coal", "Manual 2×"],
    ["fr-FR", "Dynamic Production", "Coal", "Manual 2×"],
    [undefined, "Dynamic Production", "Coal", "Manual 2×"]
]) {
    values["app.activeLocale"] = locale;
    const panel = menu().children[1];
    const rendered = flatten(panel.type(panel.props));
    assert.equal(rendered[0].props["aria-label"], title);
    const row = rendered.find(node => node?.props?.row);
    const content = flatten(row.type({ ...row.props, expanded: true }));
    assert.ok(content.includes(coal) && content.includes(label) && content.includes("1,234"));
    const group = content.find(node => node?.props?.role === "group");
    const choices = flatten(group).filter(node => node?.type === "button");
    assert.equal(choices.length, 18);
    let focused = 0;
    const buttons = choices.map((_, index) => ({ focus: () => { focused = index; } }));
    for (const [key, expected] of [["ArrowLeft", 0], ["End", 17], ["ArrowRight", 17], ["ArrowLeft", 16], ["Home", 0]]) {
        group.props.onKeyDown({ key, target: buttons[focused], currentTarget: { querySelectorAll: () => buttons },
            stopPropagation() {}, preventDefault() {} });
        assert.equal(focused, expected);
    }
    assert.deepEqual(sent, []);
    choices[5].props.onClick();
    assert.deepEqual(sent.pop(), ["DynamicProduction", "setManual", "Coal", 2]);
}
console.log("Passed Korean, English and fallback locales, keyboard navigation, and multiplier selection.");
