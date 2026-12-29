const controllers = new WeakMap();
const slotCharacters = { '0': /[0-9]/, A: /[A-Za-z]/, '*': /[0-9A-Za-z]/ };
const stateAttribute = 'data-bzs-mask-state';

function read(text, tokens, caret, edit) {
    let prefix = 0;
    let suffix = text.length;
    let shift = 0;
    if (edit) {
        const previous = edit.layout.text;
        while (prefix < edit.start && prefix < caret && text[prefix] === previous[prefix]) prefix++;
        shift = previous.length - text.length;
        while (suffix > caret && suffix + shift > edit.end
            && text[suffix - 1] === previous[suffix + shift - 1]) suffix--;
    }

    function retainedIndex(position) {
        if (position < prefix) return edit.layout.tokenIndexes[position];
        if (position >= suffix) return edit?.layout.tokenIndexes[position + shift];
        return undefined;
    }

    let offset = 0;
    let raw = '';
    let beforeCaret = 0;
    let literalBeforeCaret = -1;
    for (let index = 0; index < tokens.length; index++) {
        const token = tokens[index];
        if (token[0] === '=') {
            const previous = retainedIndex(offset);
            if (text[offset] === token[1] && (previous === undefined || tokens[previous][0] === '=')) {
                if (previous === index && offset < caret) literalBeforeCaret = index;
                offset++;
            }
            continue;
        }

        while (offset < text.length) {
            const character = text[offset];
            const previous = retainedIndex(offset);
            const literal = previous !== undefined && tokens[previous][0] === '=';
            // An edit after an existing separator starts in the next group even if the first group has a gap.
            if (literal && offset < prefix && previous > index) break;
            if (!literal && slotCharacters[token].test(character)) {
                raw += character;
                if (offset < caret) beforeCaret++;
                offset++;
                break;
            }
            // Leave an occupied character available for the next compatible slot.
            if (previous !== undefined && !literal
                && tokens.slice(index + 1).some(next => slotCharacters[next]?.test(character))) break;
            offset++;
        }
    }
    return { raw, beforeCaret, literalBeforeCaret };
}

function format(raw, tokens, slotCount) {
    let offset = 0;
    let text = '';
    let occupiedEnd = 0;
    const tokenIndexes = [];
    for (let index = 0; index < tokens.length; index++) {
        if (offset === raw.length && offset < slotCount) break;
        const token = tokens[index];
        if (token[0] === '=') {
            text += token[1];
            tokenIndexes.push(index);
        } else if (offset < raw.length && slotCharacters[token].test(raw[offset])) {
            text += raw[offset++];
            tokenIndexes.push(index);
            occupiedEnd = text.length;
        }
    }
    if (offset < slotCount) {
        text = text.slice(0, occupiedEnd);
        tokenIndexes.length = occupiedEnd;
    }
    return { text, tokenIndexes };
}

function readState(input) {
    const state = input.getAttribute(stateAttribute);
    const first = state.indexOf(':');
    const second = state.indexOf(':', first + 1);
    return { generation: Number(state.slice(0, first)), edit: Number(state.slice(first + 1, second)), raw: state.slice(second + 1) };
}

export function attach(input, tokens, generation, receiver) {
    if (!input || !input.hasAttribute(stateAttribute)) return false;
    const initial = readState(input);
    if (initial.generation !== generation) return false;
    detach(input);

    const controller = new AbortController();
    controllers.set(input, controller);
    const options = { signal: controller.signal };
    const slotCount = tokens.filter(token => token[0] !== '=').length;
    let layout = format(initial.raw, tokens, slotCount);
    let latestEdit = initial.edit;
    let edit;
    let composing = false;

    function display(text, start = input.selectionStart, end = input.selectionEnd, direction = input.selectionDirection) {
        if (input.value === text) return;
        input.value = text;
        if (document.activeElement === input) input.setSelectionRange(start, end, direction);
    }

    function synchronize() {
        const state = readState(input);
        // A render acknowledges one edit. A newer local edit or a new mask owns the field meanwhile.
        if (composing || state.generation !== generation || state.edit !== latestEdit) return;
        layout = format(state.raw, tokens, slotCount);
        display(layout.text);
    }

    display(layout.text);
    const observer = new MutationObserver(synchronize);
    observer.observe(input, { attributes: true, attributeFilter: [stateAttribute] });
    controller.signal.addEventListener('abort', () => observer.disconnect(), { once: true });
    input.addEventListener('compositionstart', () => { composing = true; }, options);
    input.addEventListener('compositionend', () => {
        composing = false;
        if (input.value === layout.text) synchronize();
    }, options);

    for (const event of ['blur', 'keydown', 'pointerdown']) {
        input.addEventListener(event, () => {
            edit = undefined;
        }, options);
    }

    input.addEventListener('input', event => {
        if (input.disabled || input.readOnly || event.isComposing) return;

        const original = input.value;
        const caret = input.selectionStart ?? original.length;
        const { raw, beforeCaret, literalBeforeCaret } = read(original, tokens, caret, edit);
        edit = undefined;
        layout = format(raw, tokens, slotCount);
        const next = layout.text;
        if (next !== original) {
            const afterLiteral = layout.tokenIndexes.indexOf(literalBeforeCaret) + 1;
            const position = Math.max(afterLiteral, format(raw.slice(0, beforeCaret), tokens, slotCount).text.length);
            display(next, position, position);
        }

        void receiver.invokeMethodAsync('CommitAsync', generation, ++latestEdit, next).catch(error => {
            if (!controller.signal.aborted) console.error(error);
        });
    }, options);

    input.addEventListener('beforeinput', event => {
        const start = input.selectionStart;
        const end = input.selectionEnd;
        if (input.disabled || input.readOnly || layout.text !== input.value) {
            if (!event.isComposing) edit = undefined;
            return;
        }

        edit = { layout, start, end };
        if (event.isComposing || !event.cancelable || event.inputType !== 'deleteContentBackward'
            || !start || start !== end || tokens[layout.tokenIndexes[start - 1]][0] !== '=') return;

        let previous = start - 1;
        while (previous >= 0 && tokens[layout.tokenIndexes[previous]][0] === '=') previous--;
        if (previous < 0) return;

        event.preventDefault();
        edit.start = previous;
        input.setRangeText('', previous, end, 'end');
        input.dispatchEvent(new Event('input', { bubbles: true }));
    }, options);
    return true;
}

export function detach(input) {
    controllers.get(input)?.abort();
    controllers.delete(input);
}
