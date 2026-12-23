import {
    EditorView,
    EditorState,
    Compartment,
    lineNumbers,
    highlightActiveLineGutter,
    bracketMatching,
    foldGutter,
    json,
    markdown,
    oneDark
} from './codemirror.bundle.js';

// view ごとの Compartment（view 破棄時に自動GC）
const editorCompartments = new WeakMap();

/**
 * 言語名に対応する拡張を返す。
 * @private
 * @param {string} lang - 'json', 'markdown' など
 * @returns {Array|object}
 */
function resolveLanguage(lang) {
    switch ((lang || '').toLowerCase()) {
        case 'json':
            return json();
        case 'markdown':
        case 'md':
            return markdown();
        default:
            return []; // ハイライトなし
    }
}

/**
 * 読み取り専用エディタを生成する。
 * @param {HTMLElement} element - 親要素（height 指定が必要）
 * @param {string} [content=''] - 初期テキスト
 * @param {string} [language=''] - 'json', 'markdown' など
 * @param {boolean} [showLineNumbers=true] - 行番号・ガターを表示
 * @param {boolean} [isWrap=false] - 折り返し
 * @returns {EditorView|null}
 */
export function createEditor(element, content = '', language = '', showLineNumbers = true, isWrap = false) {
    if (!element) return null;

    const compartments = {
        language: new Compartment(),
        lineWrapping: new Compartment(),
        lineNumbers: new Compartment()
    };

    const extensions = [
        // 読み取り専用
        EditorState.readOnly.of(true),
        EditorView.editable.of(false),

        // テーマ・装飾
        oneDark,
        bracketMatching(),

        // 動的設定
        compartments.language.of(resolveLanguage(language)),
        compartments.lineWrapping.of(isWrap ? EditorView.lineWrapping : []),
        compartments.lineNumbers.of(
            showLineNumbers ? [lineNumbers(), highlightActiveLineGutter(), foldGutter()] : []
        ),

        // レイアウト
        EditorView.theme({
            "&": {
                height: "100%",
                fontSize: "12px",
                fontFamily: "monospace"
            },
            ".cm-scroller": {
                overflow: "auto"
            }
        })
    ];

    const state = EditorState.create({
        doc: content,
        extensions: extensions
    });

    const view = new EditorView({
        state: state,
        parent: element
    });

    editorCompartments.set(view, compartments);
    return view;
}

/**
 * エディタの内容と設定を更新する。
 * @param {EditorView} view - 対象エディタ
 * @param {string} [content=''] - テキスト
 * @param {string} [language=''] - 'json', 'markdown' など
 * @param {boolean} [showLineNumbers=true] - 行番号・ガターを表示
 * @param {boolean} [isWrap=false] - 折り返し
 */
export function updateEditor(view, content = '', language = '', showLineNumbers = true, isWrap = false) {
    if (!view) return;

    const compartments = editorCompartments.get(view);
    if (!compartments) return;

    const effects = [
        compartments.language.reconfigure(resolveLanguage(language)),
        compartments.lineWrapping.reconfigure(isWrap ? EditorView.lineWrapping : []),
        compartments.lineNumbers.reconfigure(
            showLineNumbers ? [lineNumbers(), highlightActiveLineGutter(), foldGutter()] : []
        )
    ];

    // 先に長さを比較し、巨大テキストの toString() を避ける
    const hasDocChanged = view.state.doc.length !== content.length || view.state.doc.toString() !== content;

    if (hasDocChanged) {
        view.dispatch({
            changes: { from: 0, to: view.state.doc.length, insert: content },
            effects: effects
        });
    } else {
        view.dispatch({ effects: effects });
    }
}

/**
 * 最下部へスクロールする（仮想スクロール対応）。
 * @param {EditorView} view - 対象エディタ
 */
export function scrollToBottom(view) {
    if (!view) return;

    const docLength = view.state.doc.length

    const lastLine = view.state.doc.lineAt(docLength)

    view.dispatch({
        effects: EditorView.scrollIntoView(lastLine.from, {
            y: 'end',
            x: 'start',
        })
    })
}


/**
 * エディタを破棄してリソースを解放する。
 * @param {EditorView} view - 対象エディタ
 */
export function destroyEditor(view) {
    if (view) {
        editorCompartments.delete(view);
        view.destroy();
    }
}