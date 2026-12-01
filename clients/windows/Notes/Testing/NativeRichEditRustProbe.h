// Included by the standalone TOM2 probe. This adapter only handles the fixture.
using winrt::Windows::Data::Json::IJsonValue;
using winrt::Windows::Data::Json::JsonArray;
using winrt::Windows::Data::Json::JsonObject;
using winrt::Windows::Data::Json::JsonValue;

static void Put(JsonObject object, const wchar_t* name, const std::wstring& value)
{
    object.Insert(name, JsonValue::CreateStringValue(value));
}

static void Put(JsonObject object, const wchar_t* name, long value)
{
    object.Insert(name, JsonValue::CreateNumberValue(value));
}

static JsonObject Request(const wchar_t* type)
{
    JsonObject request;
    Put(request, L"type", std::wstring(type));
    return request;
}

class OfflineProbe
{
public:
    OfflineProbe(const std::filesystem::path& dll, const std::filesystem::path& directory)
    {
        module = LoadLibraryExW(std::filesystem::absolute(dll).c_str(), nullptr,
            LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR | LOAD_LIBRARY_SEARCH_SYSTEM32);
        if (!module)
            throw std::runtime_error("LoadLibraryExW notes_ffi.dll");
        try
        {
            open = Load<Open>("notes_offline_open");
            call = Load<Call>("notes_offline_call");
            close = Load<Close>("notes_offline_free");
            release = Load<Release>("notes_m0_string_free");
            const auto path = directory.u8string();
            Reply(open(reinterpret_cast<const char*>(path.c_str()), nullptr, &session));
        }
        catch (...)
        {
            if (session)
                close(session);
            FreeLibrary(module);
            throw;
        }
    }

    OfflineProbe(const OfflineProbe&) = delete;
    OfflineProbe& operator=(const OfflineProbe&) = delete;

    ~OfflineProbe()
    {
        close(session);
        FreeLibrary(module);
    }

    IJsonValue Send(const JsonObject& request) const
    {
        return Reply(call(session, winrt::to_string(request.Stringify()).c_str()));
    }

private:
    using Open = char* (*)(const char*, const char*, void**);
    using Call = char* (*)(void*, const char*);
    using Close = void (*)(void*);
    using Release = void (*)(char*);
    HMODULE module = nullptr;
    void* session = nullptr;
    Open open = nullptr;
    Call call = nullptr;
    Close close = nullptr;
    Release release = nullptr;

    template<class Function> Function Load(const char* name) const
    {
        const auto function = GetProcAddress(module, name);
        if (!function)
            throw std::runtime_error(name);
        return reinterpret_cast<Function>(function);
    }

    IJsonValue Reply(char* bytes) const
    {
        if (!bytes)
            throw std::runtime_error("Empty Rust reply");
        const std::unique_ptr<char, Release> reply(bytes, release);
        const auto object = JsonObject::Parse(winrt::to_hstring(reply.get()));
        if (object.HasKey(L"error"))
            throw std::runtime_error(winrt::to_string(object.GetNamedString(L"error")));
        return object.GetNamedValue(L"value");
    }
};

static std::wstring TextAt(ITextDocument* document, CHARRANGE span)
{
    ComPtr<ITextRange> range;
    Check(document->Range(span.cpMin, span.cpMax, &range));
    return ReadText(range.Get());
}

static void SetTextAt(ITextDocument* document, CHARRANGE span, const std::wstring& value)
{
    ComPtr<ITextRange> range;
    Check(document->Range(span.cpMin, span.cpMax, &range));
    const auto text = SysAllocStringLen(value.data(), static_cast<UINT>(value.size()));
    if (!text)
        throw std::bad_alloc();
    const auto result = range->SetText(text);
    SysFreeString(text);
    Check(result);
}

static JsonObject Replacement(const std::wstring& id, long start, long end, const std::wstring& text)
{
    auto op = Request(L"replace");
    Put(op, L"id", id);
    Put(op, L"start", start);
    Put(op, L"end", end);
    Put(op, L"text", text);
    return op;
}

static JsonObject CellContent(const std::wstring& text, bool bold)
{
    JsonObject content;
    JsonArray marks;
    if (bold)
        marks.Append(JsonObject::Parse(LR"({"start":0,"end":2,"style":"bold"})"));
    Put(content, L"text", text);
    content.Insert(L"marks", marks);
    return content;
}

static JsonObject OpenFixtureNote(const OfflineProbe& store, const std::wstring& note)
{
    auto request = Request(L"open_note");
    Put(request, L"id", note);
    return store.Send(request).GetObject();
}

constexpr UINT SettleComposition = WM_APP + 1;

struct RustProbe
{
    HWND window;
    HWND editor;
    ITextDocument* document;
    const TextSpans& spans;
    const std::string& fixture;
    OfflineProbe& store;
    const bool interactive;
    const bool embedded;
    FILE* log;
    PointerProjection pointer;
    const std::wstring original;
    std::wstring note;
    std::wstring headId;
    long revision = 0;
    CHARRANGE beforeEdit{};
    CHARRANGE composition{};
    bool undoAvailable = false;
    bool composing = false;
    bool observedIme = false;
    bool endedIme = false;
    bool cancelIme = false;
    bool completeRequested = false;
    bool failed = false;

    RustProbe(HWND window, HWND editor, ITextDocument* document, const TextSpans& spans,
        const std::string& fixture, OfflineProbe& store, bool interactive, bool embedded = false, FILE* log = stdout)
        : window(window), editor(editor), document(document), spans(spans), fixture(fixture), store(store),
          interactive(interactive), embedded(embedded), log(log),
          pointer{document, spans, -1, -1, false, false, {}, log}, original(ReadDocument(document)) {}

    void Report(const std::wstring& result)
    {
        if (!embedded)
            SetWindowTextW(window, (L"Notes TOM2 Rust probe | " + result).c_str());
        fprintf(log, "%s\n", winrt::to_string(result).c_str());
        fflush(log);
    }

    JsonObject Apply(const JsonArray& operations)
    {
        auto request = Request(L"apply");
        JsonObject batch;
        Put(batch, L"revision", revision);
        batch.Insert(L"operations", operations);
        request.Insert(L"batch", batch);
        const auto result = store.Send(request).GetObject();
        if (result.GetNamedNumber(L"revision") != revision + 1)
            throw std::runtime_error("Expected one Rust revision");
        ++revision;
        return result;
    }

    void Seed()
    {
        auto create = Request(L"create_note");
        Put(create, L"folder", std::wstring(L"inbox"));
        note = store.Send(create).GetString().c_str();
        const auto snapshot = OpenFixtureNote(store, note);
        headId = snapshot.GetNamedArray(L"blocks").GetObjectAt(0).GetNamedString(L"id").c_str();
        const auto head = TextAt(document, spans[0]);
        JsonArray ops;
        ops.Append(Replacement(headId, 0, 0, head));
        auto insert = Request(L"insert_at");
        Put(insert, L"id", headId);
        Put(insert, L"start", static_cast<long>(head.size()));
        Put(insert, L"end", static_cast<long>(head.size()));
        Put(insert, L"tail_id", std::wstring(L"after"));
        auto table = JsonObject::Parse(LR"({"id":"table","kind":"table"})");
        JsonArray rows;
        for (size_t row = 0; row < 2; ++row)
        {
            JsonArray cells;
            for (size_t column = 0; column < 2; ++column)
            {
                const size_t index = 1 + row * 2 + column;
                cells.Append(CellContent(TextAt(document, spans[index]), index == 1));
            }
            rows.Append(cells);
        }
        table.Insert(L"rows", rows);
        insert.Insert(L"block", table);
        ops.Append(insert);
        ops.Append(Replacement(L"after", 0, 0, TextAt(document, spans.back())));
        Apply(ops);
    }

    bool HasCrossSelection() const
    {
        const auto low = (std::min)(pointer.anchor, pointer.active);
        const auto high = (std::max)(pointer.anchor, pointer.active);
        return low >= spans[0].cpMin && low < spans[0].cpMax && high > spans[1].cpMin && high <= spans[1].cpMax;
    }

    bool HasCellSelection() const
    {
        const auto low = (std::min)(pointer.anchor, pointer.active);
        const auto high = (std::max)(pointer.anchor, pointer.active);
        return low >= spans[1].cpMin && high <= spans[1].cpMax;
    }

    void Select(long anchor, long active)
    {
        pointer.anchor = anchor;
        pointer.active = active;
        if (!ProjectSelection(document, spans, anchor, active))
            throw std::runtime_error("Lost TOM2 selection");
    }

    void Commit(const std::wstring& text)
    {
        const bool cellOnly = HasCellSelection();
        if (undoAvailable || (!cellOnly && !HasCrossSelection()))
            throw std::runtime_error("Select in the first cell or across the first paragraph and cell before editing");
        if (ReadDocument(document) != original)
            throw std::runtime_error("Fixture text changed before the Rust batch");
        const auto low = (std::min)(pointer.anchor, pointer.active);
        const auto high = (std::max)(pointer.anchor, pointer.active);
        const auto head = TextAt(document, spans[0]);
        const auto cell = TextAt(document, spans[1]);
        JsonArray operations;
        if (!cellOnly)
            operations.Append(Replacement(headId, low - spans[0].cpMin, static_cast<long>(head.size()), text));
        const auto cellStart = cellOnly ? low - spans[1].cpMin : 0;
        const auto cellEnd = high - spans[1].cpMin;
        auto editCell = Replacement(L"table", cellStart, cellEnd, cellOnly ? text : L"");
        editCell.Insert(L"cell", JsonObject::Parse(LR"({"row":0,"column":0})"));
        operations.Append(editCell);
        const auto update = Apply(operations);
        const auto patches = update.GetNamedArray(L"patches");
        if (patches.Size() != (cellOnly ? 1u : 2u))
            throw std::runtime_error("Expected the exact patches for the selection");
        const auto keptHead = cellOnly ? head : head.substr(0, low - spans[0].cpMin) + text;
        auto keptCell = cell;
        keptCell.replace(cellStart, cellEnd - cellStart, cellOnly ? text : L"");
        bool headMatched = cellOnly;
        bool tableMatched = false;
        for (const auto& patch : patches)
        {
            const auto block = patch.GetObject().GetNamedObject(L"block");
            const auto id = block.GetNamedString(L"id");
            if (id == headId)
                headMatched = block.GetNamedObject(L"content").GetNamedString(L"text") == keptHead;
            if (id == L"table")
            {
                const auto rows = block.GetNamedArray(L"rows");
                tableMatched = rows.Size() == 2 && rows.GetArrayAt(0).Size() == 2 && rows.GetArrayAt(1).Size() == 2 &&
                    rows.GetArrayAt(0).GetObjectAt(0).GetNamedString(L"text") == keptCell &&
                    rows.GetArrayAt(0).GetObjectAt(1).GetNamedString(L"text") == TextAt(document, spans[2]) &&
                    rows.GetArrayAt(1).GetObjectAt(0).GetNamedString(L"text") == TextAt(document, spans[3]) &&
                    rows.GetArrayAt(1).GetObjectAt(1).GetNamedString(L"text") == TextAt(document, spans[4]);
            }
        }
        if (!headMatched || !tableMatched)
            throw std::runtime_error("Rust patches did not preserve the unselected content");
        beforeEdit = {pointer.anchor, pointer.active};
        undoAvailable = true;
        auto expected = original;
        if (cellOnly)
        {
            SetTextAt(document, {low, high}, text);
            expected.replace(low, high - low, text);
        }
        else
        {
            SetTextAt(document, {spans[1].cpMin, high}, L"");
            SetTextAt(document, {low, spans[0].cpMax}, text);
            expected.erase(spans[1].cpMin, high - spans[1].cpMin);
            expected.replace(low, spans[0].cpMax - low, text);
        }
        if (ReadDocument(document) != expected)
            throw std::runtime_error("Visible Rich Edit document differs from the Rust edit");
        Report(L"Rust ACK " + std::to_wstring(revision) + L" | " + text);
    }

    void Undo()
    {
        if (!undoAvailable)
            return;
        auto undo = Request(L"history");
        Put(undo, L"revision", revision);
        undo.Insert(L"redo", JsonValue::CreateBooleanValue(false));
        const auto result = store.Send(undo).GetObject();
        if (result.GetNamedNumber(L"revision") != revision + 1)
            throw std::runtime_error("Rust undo did not advance by one revision");
        ++revision;
        bool restoredBold = false;
        for (const auto& patch : result.GetNamedArray(L"patches"))
        {
            const auto block = patch.GetObject().GetNamedObject(L"block");
            if (block.GetNamedString(L"id") == L"table")
            {
                const auto first = block.GetNamedArray(L"rows").GetArrayAt(0).GetObjectAt(0);
                restoredBold = first.GetNamedArray(L"marks").GetObjectAt(0).GetNamedString(L"style") == L"bold";
            }
        }
        if (!restoredBold)
            throw std::runtime_error("Rust undo did not restore the original mark");
        LoadFixture(editor, fixture);
        undoAvailable = false;
        Select(beforeEdit.cpMin, beforeEdit.cpMax);
        if (ReadDocument(document) != original)
            throw std::runtime_error("Undo did not restore the exact document");
        Report(L"Rust undo " + std::to_wstring(revision) + L" | " +
            std::to_wstring(pointer.anchor) + L" -> " + std::to_wstring(pointer.active));
    }

    void BeginComposition()
    {
        if (composing || undoAvailable || (!HasCrossSelection() && !HasCellSelection()))
            return;
        composition = {pointer.anchor, pointer.active};
        const auto low = (std::min)(composition.cpMin, composition.cpMax);
        if (ReadDocument(document) != original)
            throw std::runtime_error("Fixture text changed before composition");
        // Give Telex a word boundary on both sides of the staged input. The separators
        // are only in the Rich Edit view and disappear before issuing the Rust batch.
        Select(low, low);
        SetTextAt(document, {low, low}, L"  ");
        Select(low + 1, low + 1);
        composing = true;
        observedIme = false;
        endedIme = false;
        cancelIme = false;
        completeRequested = false;
        Report(L"Telex trial armed");
    }

    void Settle(bool cancel)
    {
        if (!composing)
            return;
        cancel = cancel || cancelIme;
        if (!cancel && (!endedIme || !completeRequested))
            return;
        const auto input = ReadDocument(document);
        const auto low = (std::min)(composition.cpMin, composition.cpMax);
        auto staged = original;
        staged.insert(low, L"  ");
        const auto count = input.size() >= staged.size() ? input.size() - staged.size() : 0;
        const auto text = input.substr(low + 1, count);
        const bool valid = input == staged.substr(0, low + 1) + text + staged.substr(low + 1);
        composing = false;
        LoadFixture(editor, fixture);
        Select(composition.cpMin, composition.cpMax);
        if (!observedIme)
        {
            Report(L"IME event not observed | Rust revision " + std::to_wstring(revision));
            return;
        }
        if (cancel || text.empty())
        {
            Report(L"Telex cancel | Rust revision " + std::to_wstring(revision));
            return;
        }
        if (!valid)
            throw std::runtime_error("IME modified text outside the staging caret");
        Commit(text);
    }
};

static std::wstring TelexProfileStatus(bool activate, bool& telexActive)
{
    const GUID profileClass{0xC2CB2CF0, 0xAF47, 0x413E, {0x97, 0x80, 0x8B, 0xC3, 0xA3, 0xC1, 0x60, 0x68}};
    const GUID profileId{0x5FB02EC5, 0x0A77, 0x4684, {0xB4, 0xFA, 0xDE, 0xF8, 0xA2, 0x19, 0x56, 0x28}};
    const GUID profilesManager{0x33C53A50, 0xF456, 0x4884, {0xB0, 0x49, 0x85, 0xFD, 0x64, 0x3E, 0xCF, 0xED}};
    const GUID keyboardCategory{0x34745C63, 0xB2F0, 0x4784, {0x8B, 0x67, 0x5E, 0x12, 0xC8, 0x70, 0x1A, 0x31}};
    constexpr LANGID vietnamese = 0x042a;
    ComPtr<ITfInputProcessorProfileMgr> profiles;
    auto result = CoCreateInstance(profilesManager, nullptr, CLSCTX_INPROC_SERVER, IID_PPV_ARGS(&profiles));
    HRESULT languageResult = S_FALSE;
    if (SUCCEEDED(result) && activate)
    {
        ComPtr<ITfInputProcessorProfiles> languages;
        languageResult = profiles.As(&languages);
        if (SUCCEEDED(languageResult))
        {
            LANGID current = 0;
            languageResult = languages->GetCurrentLanguage(&current);
            if (SUCCEEDED(languageResult) && current != vietnamese)
                languageResult = languages->ChangeCurrentLanguage(vietnamese);
        }
        result = profiles->ActivateProfile(TF_PROFILETYPE_INPUTPROCESSOR, vietnamese, profileClass, profileId,
            nullptr, TF_IPPMF_FORPROCESS);
    }
    TF_INPUTPROCESSORPROFILE active{};
    const auto activeResult = profiles ? profiles->GetActiveProfile(keyboardCategory, &active) : E_FAIL;
    telexActive = activeResult == S_OK && IsEqualGUID(active.guidProfile, profileId);
    wchar_t status[180];
    swprintf_s(status, L"Telex profile %ls 0x%08lX | language switch 0x%08lX | active profile 0x%08lX | Telex active=%d",
        activate ? L"activation" : L"check", result, languageResult, activeResult, telexActive);
    return status;
}

static void ReportTelexProfile(RustProbe& state, bool activate)
{
    bool active = false;
    state.Report(TelexProfileStatus(activate, active));
}

static LRESULT CALLBACK RustProbeKeys(HWND editor, UINT message, WPARAM keys, LPARAM position,
    UINT_PTR, DWORD_PTR reference)
{
    auto& state = *reinterpret_cast<RustProbe*>(reference);
    try
    {
        if (message == WM_SETFOCUS || message == WM_KILLFOCUS)
        {
            puts(message == WM_SETFOCUS ? "Rich Edit got focus" : "Rich Edit lost focus");
            fflush(stdout);
        }
        if (message == WM_KEYDOWN)
        {
            fprintf(state.log, "WM_KEYDOWN %llu shift=%d ctrl=%d\n", static_cast<unsigned long long>(keys),
                GetKeyState(VK_SHIFT) < 0, GetKeyState(VK_CONTROL) < 0);
            fflush(state.log);
            switch (keys)
            {
            case VK_F2:
                if (state.interactive && !state.composing)
                    ReportTelexProfile(state, false);
                state.BeginComposition();
                return 0;
            case VK_F5: if (!state.composing && !state.undoAvailable)
                    state.Select(state.spans[0].cpMin + 2, state.spans[1].cpMin + 2);
                return 0;
            case VK_F6: ReportTelexProfile(state, true); return 0;
            case VK_F7: if (!state.composing && !state.undoAvailable)
                {
                    LoadFixture(editor, state.fixture);
                    const auto caret = state.spans[0].cpMin + 2;
                    state.Select(caret, caret);
                    state.Report(L"Fixture reset | caret " + std::to_wstring(caret));
                }
                return 0;
            case VK_F8: if (!state.composing && !state.undoAvailable)
                {
                    const auto caret = state.spans[1].cpMax;
                    state.Select(caret, caret);
                    state.Report(L"Cell caret after emoji: " + std::to_wstring(caret));
                }
                return 0;
            case 'Z': if (GetKeyState(VK_CONTROL) < 0 && !state.composing)
                {
                    state.Undo();
                    return 0;
                }
                break;
            }
            if (state.composing && (keys == VK_F3 || keys == VK_F4))
            {
                state.cancelIme = keys == VK_F4;
                state.completeRequested = keys == VK_F3;
                const auto context = ImmGetContext(editor);
                bool notified = false;
                if (context)
                {
                    notified = ImmNotifyIME(context, NI_COMPOSITIONSTR, keys == VK_F3 ? CPS_COMPLETE : CPS_CANCEL, 0) != FALSE;
                    ImmReleaseContext(editor, context);
                }
                state.Report(std::wstring(keys == VK_F3 ? L"IME complete requested" : L"IME cancel requested") +
                    L" | IMM notified=" + std::to_wstring(notified));
                if (state.cancelIme || !state.observedIme)
                    PostMessageW(state.window, SettleComposition, TRUE, reinterpret_cast<LPARAM>(&state));
                else if (state.endedIme)
                    PostMessageW(state.window, SettleComposition, FALSE, reinterpret_cast<LPARAM>(&state));
                return 0;
            }
            if (!state.composing && (keys == VK_LEFT || keys == VK_RIGHT) && GetKeyState(VK_SHIFT) < 0)
            {
                if (state.undoAvailable)
                    return 0;
                const auto result = DefSubclassProc(editor, message, keys, position);
                state.Report(L"Shift+Arrow " + std::to_wstring(state.pointer.anchor) + L" -> " +
                    std::to_wstring(state.pointer.active));
                return result;
            }
            if (!state.composing && keys == VK_DELETE && state.HasCrossSelection())
            {
                if (!state.interactive)
                    state.Commit(L"");
                return 0;
            }
            if (state.interactive && !state.composing)
                return 0;
        }
        if (state.interactive && !state.composing &&
            (message == WM_CHAR || message == WM_UNICHAR || message == WM_CUT || message == WM_PASTE || message == WM_CLEAR))
            return 0;
        if (message == WM_CHAR && !state.composing && keys >= 32 && keys != 127)
        {
            if (!state.undoAvailable && state.HasCrossSelection())
                state.Commit(std::wstring(1, static_cast<wchar_t>(keys)));
            return 0;
        }
        if (state.composing && message == WM_IME_COMPOSITION)
        {
            fprintf(state.log, "WM_IME_COMPOSITION flags=0x%llX\n", static_cast<unsigned long long>(position));
            fflush(state.log);
        }
        if (state.composing && message == WM_IME_STARTCOMPOSITION)
        {
            state.observedIme = true;
            state.endedIme = false;
            state.Report(L"WM_IME_STARTCOMPOSITION");
        }
        if (state.composing && message == WM_IME_ENDCOMPOSITION)
        {
            const auto result = DefSubclassProc(editor, message, keys, position);
            state.endedIme = true;
            if (state.completeRequested)
                PostMessageW(state.window, SettleComposition, FALSE, reinterpret_cast<LPARAM>(&state));
            return result;
        }
        // The fixture spans are valid again after undo or after composition is settled.
        if ((state.composing || state.undoAvailable) &&
            (message == WM_LBUTTONDOWN || message == WM_LBUTTONUP || message == WM_MOUSEMOVE))
            return 0;
    }
    catch (const std::exception& error)
    {
        state.failed = true;
        state.Report(winrt::to_hstring(error.what()).c_str());
        return 0;
    }
    catch (const winrt::hresult_error& error)
    {
        state.failed = true;
        state.Report(error.message().c_str());
        return 0;
    }
    return DefSubclassProc(editor, message, keys, position);
}

static LRESULT CALLBACK RustProbeWindow(HWND window, UINT message, WPARAM keys, LPARAM position,
    UINT_PTR, DWORD_PTR reference)
{
    auto& state = *reinterpret_cast<RustProbe*>(reference);
    try
    {
        switch (message)
        {
        case WM_SIZE:
            if (!state.embedded)
            {
                MoveWindow(state.editor, 0, 0, LOWORD(position), HIWORD(position), TRUE);
                return 0;
            }
            break;
        case WM_ACTIVATE:
            if (!state.embedded && LOWORD(keys) != WA_INACTIVE)
                SetFocus(state.editor);
            break;
        case WM_NOTIFY:
        {
            const auto note = reinterpret_cast<NMHDR*>(position);
            if (!note)
                break;
            if (state.composing && note->hwndFrom == state.editor && note->code == EN_STARTCOMPOSITION)
            {
                state.observedIme = true;
                state.endedIme = false;
                state.Report(L"EN_STARTCOMPOSITION");
            }
            if (state.composing && note->hwndFrom == state.editor && note->code == EN_ENDCOMPOSITION)
            {
                const auto end = reinterpret_cast<ENDCOMPOSITIONNOTIFY*>(position);
                state.Report(L"EN_ENDCOMPOSITION " + std::to_wstring(end->dwCode));
                if ((end->dwCode & ECN_ENDCOMPOSITION) != 0)
                {
                    state.endedIme = true;
                    if (state.completeRequested)
                        PostMessageW(window, SettleComposition, FALSE, reinterpret_cast<LPARAM>(&state));
                }
            }
            break;
        }
        case SettleComposition:
            if (position == reinterpret_cast<LPARAM>(&state))
            {
                state.Settle(keys != 0);
                return 0;
            }
            break;
        case WM_DESTROY:
            if (!state.embedded)
            {
                PostQuitMessage(state.failed ? 1 : 0);
                return 0;
            }
            break;
        }
    }
    catch (const std::exception& error)
    {
        state.failed = true;
        state.Report(winrt::to_hstring(error.what()).c_str());
        return 0;
    }
    catch (const winrt::hresult_error& error)
    {
        state.failed = true;
        state.Report(error.message().c_str());
        return 0;
    }
    return DefSubclassProc(window, message, keys, position);
}

static void RunRustProbe(const std::string& fixture, const std::filesystem::path& dll,
    const std::filesystem::path& directory, bool interactive)
{
    const auto window = CreateWindowExW(0, L"STATIC", L"Notes TOM2 Rust probe",
        WS_OVERLAPPEDWINDOW | WS_CLIPCHILDREN, 100, 100, 760, 480, nullptr, nullptr, GetModuleHandleW(nullptr), nullptr);
    if (!window)
        throw std::runtime_error("Create Rust probe window");
    try
    {
        const auto editor = CreateWindowExW(0, MSFTEDIT_CLASS, L"Notes canvas",
            WS_CHILD | WS_VISIBLE | WS_TABSTOP | ES_MULTILINE | ES_NOHIDESEL,
            0, 0, 720, 430, window, nullptr, GetModuleHandleW(nullptr), nullptr);
        if (!editor)
            throw std::runtime_error("Create Rust probe editor");
        SendMessageW(editor, EM_SETEDITSTYLE, SES_USECTF, SES_USECTF);
        SendMessageW(editor, EM_SETEVENTMASK, 0, ENM_STARTCOMPOSITION | ENM_ENDCOMPOSITION);
        LoadFixture(editor, fixture);
        const auto document = OpenDocument(editor);
        const TextSpans spans{Find(editor, L"Trước bảng"), Find(editor, L"A1 Tiếng Việt 😀"),
            Find(editor, L"A2"), Find(editor, L"B1"), Find(editor, L"B2"), Find(editor, L"Sau bảng")};
        OfflineProbe store(dll, directory);
        RustProbe state(window, editor, document.Get(), spans, fixture, store, interactive);
        state.Seed();
        const auto removeCallbacks = [editor](HWND parent) {
            RemoveWindowSubclass(editor, RustProbeKeys, 2);
            RemoveWindowSubclass(editor, ProjectDrag, 1);
            RemoveWindowSubclass(parent, RustProbeWindow, 1);
        };
        const std::unique_ptr<std::remove_pointer_t<HWND>, decltype(removeCallbacks)> callbacks(window, removeCallbacks);
        if (!SetWindowSubclass(window, RustProbeWindow, 1, reinterpret_cast<DWORD_PTR>(&state)) ||
            !SetWindowSubclass(editor, ProjectDrag, 1, reinterpret_cast<DWORD_PTR>(&state.pointer)) ||
            !SetWindowSubclass(editor, RustProbeKeys, 2, reinterpret_cast<DWORD_PTR>(&state)))
            throw std::runtime_error("SetWindowSubclass Rust probe");
        const auto anchor = spans[0].cpMin + 2;
        const auto active = spans[1].cpMin + 2;
        state.Select(anchor, interactive ? anchor : active);
        if (interactive)
        {
            state.Report(L"Ready | F7 reset | F5 select | F8 cell caret | F6 Telex | F2 arm | F3 commit | F4 cancel");
            ShowWindow(window, SW_SHOW);
            SetForegroundWindow(window);
            SetFocus(editor);
            MSG message;
            while (GetMessageW(&message, nullptr, 0, 0) > 0)
            {
                TranslateMessage(&message);
                DispatchMessageW(&message);
            }
        }
        else
        {
            SendMessageW(editor, WM_CHAR, L'X', 1);
            if (!state.undoAvailable || state.revision != 2 || state.failed)
                throw std::runtime_error("Expected one saved Rust edit from the host's WM_CHAR");
            OfflineProbe reopened(dll, directory);
            const auto persisted = OpenFixtureNote(reopened, state.note);
            const auto blocks = persisted.GetNamedArray(L"blocks");
            if (persisted.GetNamedNumber(L"revision") != 2 ||
                blocks.GetObjectAt(0).GetNamedObject(L"content").GetNamedString(L"text") != L"TrX" ||
                blocks.GetObjectAt(1).GetNamedArray(L"rows").GetArrayAt(0).GetObjectAt(0).GetNamedString(L"text") != L" Tiếng Việt 😀")
                throw std::runtime_error("Reopen did not see the exact persisted edit");
            state.Undo();
            if (state.revision != 3 || state.pointer.anchor != anchor || state.pointer.active != active)
                throw std::runtime_error("Rust undo did not restore the directed selection");
            state.Report(L"Rust same-host save, reopen and undo PASS");

            auto replayStaging = [&](long caret) {
                state.BeginComposition();
                SetTextAt(document.Get(), {caret + 1, caret + 1}, L"tiếng");
                NMHDR start{editor, 0, EN_STARTCOMPOSITION};
                SendMessageW(window, WM_NOTIFY, 0, reinterpret_cast<LPARAM>(&start));
            };
            replayStaging(anchor);
            ENDCOMPOSITIONNOTIFY end{{editor, 0, EN_ENDCOMPOSITION}, ECN_ENDCOMPOSITION | ECN_NEWTEXT};
            SendMessageW(window, WM_NOTIFY, 0, reinterpret_cast<LPARAM>(&end));
            state.Settle(false);
            if (state.revision != 3 || !state.composing)
                throw std::runtime_error("Intermediate composition end should not save the staged word");
            state.completeRequested = true;
            state.Settle(false);
            if (state.revision != 4 || !state.undoAvailable ||
                TextAt(document.Get(), {anchor, anchor + 5}) != L"tiếng")
                throw std::runtime_error("Staged composition replay did not persist the committed word");
            state.Undo();
            state.Select(active, anchor);
            replayStaging(anchor);
            state.Settle(true);
            if (state.revision != 5 || state.undoAvailable || ReadDocument(document.Get()) != state.original ||
                state.pointer.anchor != active || state.pointer.active != anchor)
                throw std::runtime_error("Staged composition replay changed data after cancel");
            state.Report(L"Synthetic composition commit and cancel replay PASS");
            const auto cellCaret = spans[1].cpMax;
            state.Select(cellCaret, cellCaret);
            replayStaging(cellCaret);
            SendMessageW(window, WM_NOTIFY, 0, reinterpret_cast<LPARAM>(&end));
            state.completeRequested = true;
            state.Settle(false);
            if (state.revision != 6 || !state.undoAvailable ||
                TextAt(document.Get(), {cellCaret, cellCaret + 5}) != L"tiếng")
                throw std::runtime_error("In-cell composition did not persist text after the emoji");
            state.Undo();
            if (state.revision != 7 || state.pointer.anchor != cellCaret || state.pointer.active != cellCaret)
                throw std::runtime_error("In-cell undo did not restore the caret");
            state.Report(L"Synthetic in-cell composition after emoji and undo PASS");
        }
        if (state.failed)
            throw std::runtime_error("Rust probe failed");
    }
    catch (...)
    {
        if (IsWindow(window))
            DestroyWindow(window);
        throw;
    }
    if (IsWindow(window))
        DestroyWindow(window);
}
