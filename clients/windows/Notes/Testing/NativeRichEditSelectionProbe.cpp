// Standalone Windows SDK probe. Run from an x64 Native Tools command prompt.
#include <windows.h>
#include <windowsx.h>
#include <commctrl.h>
#include <richedit.h>
#include <richole.h>
#include <tom.h>
#include <wrl/client.h>
#include <algorithm>
#include <array>
#include <climits>
#include <cstdio>
#include <fstream>
#include <iterator>
#include <memory>
#include <stdexcept>
#include <share.h>
#include <string>
#include <type_traits>
#include <vector>
#include <filesystem>
#include <imm.h>
#include <msctf.h>
#include <winrt/Windows.Data.Json.h>
#include <winrt/Windows.Foundation.Collections.h>

using Microsoft::WRL::ComPtr;

static void Check(HRESULT result)
{
    if (FAILED(result))
        throw std::runtime_error("Rich Edit API failed: " + std::to_string(result));
}

struct RtfInput
{
    std::string bytes;
    size_t offset = 0;
};

static DWORD CALLBACK ReadRtf(DWORD_PTR cookie, LPBYTE buffer, LONG capacity, LONG* count)
{
    auto& input = *reinterpret_cast<RtfInput*>(cookie);
    auto remaining = input.bytes.size() - input.offset;
    auto size = remaining < static_cast<size_t>(capacity) ? remaining : capacity;
    memcpy(buffer, input.bytes.data() + input.offset, size);
    input.offset += size;
    *count = static_cast<LONG>(size);
    return 0;
}

static void LoadFixture(HWND editor, const std::string& fixture)
{
    RtfInput input{fixture};
    EDITSTREAM stream{reinterpret_cast<DWORD_PTR>(&input), 0, ReadRtf};
    SendMessageW(editor, EM_STREAMIN, SF_RTF, reinterpret_cast<LPARAM>(&stream));
    Check(HRESULT_FROM_WIN32(stream.dwError));
}

static ComPtr<ITextDocument> OpenDocument(HWND editor)
{
    ComPtr<IRichEditOle> ole;
    if (!SendMessageW(editor, EM_GETOLEINTERFACE, 0, reinterpret_cast<LPARAM>(ole.GetAddressOf())))
        throw std::runtime_error("EM_GETOLEINTERFACE");
    ComPtr<ITextDocument> document;
    Check(ole.As(&document));
    return document;
}

static void PrintRange(const char* method, ITextRange* range, HRESULT result)
{
    long start = -1;
    long end = -1;
    Check(range->GetStart(&start));
    Check(range->GetEnd(&end));
    printf("  %s: %ld..%ld (0x%08lX)\n", method, start, end, result);
}

static void PrintSelection(const char* method, ITextSelection* selection, HRESULT result)
{
    PrintRange(method, selection, result);
    ComPtr<ITextRange2> selection2;
    Check(selection->QueryInterface(IID_PPV_ARGS(&selection2)));
    long count = 0;
    Check(selection2->GetCount(&count));
    for (long index = 0; index < count; ++index)
    {
        long start = -1;
        long end = -1;
        Check(selection2->GetSubrange(index, &start, &end));
        printf("    subrange %ld: %ld..%ld\n", index, start, end);
    }
}

static CHARRANGE Find(HWND editor, const wchar_t* needle)
{
    FINDTEXTEXW search{{0, -1}, const_cast<wchar_t*>(needle), {}};
    if (SendMessageW(editor, EM_FINDTEXTEXW, FR_DOWN, reinterpret_cast<LPARAM>(&search)) < 0)
        throw std::runtime_error("Expected fixture text");
    return search.chrgText;
}

static void CompareSelection(ITextDocument* document, long anchor, long active)
{
    printf("Anchor %ld, active %ld\n", anchor, active);
    ComPtr<ITextSelection> selection;
    Check(document->GetSelection(&selection));
    ComPtr<ITextRange2> selection2;
    Check(selection.As(&selection2));
    ComPtr<ITextRange> range;
    Check(document->Range(anchor, active, &range));
    PrintRange("Document.Range", range.Get(), S_OK);
    PrintSelection("Range.Select", selection.Get(), range->Select());
    PrintSelection("Selection.SetRange", selection.Get(), selection->SetRange(anchor, active));
    Check(selection->SetRange(anchor, anchor));
    PrintSelection("Selection.SetActiveSubrange", selection.Get(), selection2->SetActiveSubrange(anchor, active));
    Check(selection->SetRange(anchor, anchor));
    PrintSelection("Selection.AddSubrange", selection.Get(), selection2->AddSubrange(anchor, active, tomTrue));
    Check(selection->SetRange(anchor, anchor));
    long delta = 0;
    const auto result = active > anchor
        ? selection->MoveRight(tomCharacter, active - anchor, tomExtend, &delta)
        : selection->MoveLeft(tomCharacter, anchor - active, tomExtend, &delta);
    PrintSelection("Selection.MoveRight/Left(extend)", selection.Get(), result);
}

static void ClearSelection(ITextSelection* selection, ITextRange2* selection2)
{
    Check(selection->SetRange(0, 0));
    long count = 0;
    Check(selection2->GetCount(&count));
    if (count > 1)
        throw std::runtime_error("TOM2 left previous subranges after collapsing selection");
}

static ComPtr<ITextSelection> SetSeparatedSelection(ITextDocument* document, CHARRANGE before, CHARRANGE cell)
{
    ComPtr<ITextSelection> selection;
    Check(document->GetSelection(&selection));
    ComPtr<ITextRange2> selection2;
    Check(selection.As(&selection2));
    ClearSelection(selection.Get(), selection2.Get());
    Check(selection->SetRange(before.cpMin + 2, before.cpMax));
    Check(selection2->AddSubrange(cell.cpMin, cell.cpMin + 2, tomTrue));
    return selection;
}

static long ItalicAt(ITextDocument* document, long cp)
{
    ComPtr<ITextRange> range;
    ComPtr<ITextFont> font;
    long italic = tomUndefined;
    Check(document->Range(cp, cp + 1, &range));
    Check(range->GetFont(&font));
    Check(font->GetItalic(&italic));
    return italic;
}

static std::wstring ReadText(ITextRange* range)
{
    BSTR selected = nullptr;
    Check(range->GetText(&selected));
    std::wstring text(selected, SysStringLen(selected));
    SysFreeString(selected);
    return text;
}

static std::wstring ReadDocument(ITextDocument* document)
{
    ComPtr<ITextRange> range;
    long moved = 0;
    Check(document->Range(0, 0, &range));
    Check(range->Expand(tomStory, &moved));
    return ReadText(range.Get());
}

static void CompareSeparatedSelection(HWND editor, ITextDocument* document, CHARRANGE before, CHARRANGE cell)
{
    printf("Separated spans %ld..%ld + %ld..%ld\n", before.cpMin + 2, before.cpMax, cell.cpMin, cell.cpMin + 2);
    auto selection = SetSeparatedSelection(document, before, cell);
    PrintSelection("Selection.AddSubrange (cell only)", selection.Get(), S_OK);
    printf("  Selection.GetText length: %zu\n", ReadText(selection.Get()).size());
    ComPtr<ITextFont> font;
    Check(selection->GetFont(&font));
    Check(font->SetItalic(tomTrue));
    printf("  Selection.Font.SetItalic: paragraph=%ld cell=%ld outside=%ld\n",
        ItalicAt(document, before.cpMin + 2), ItalicAt(document, cell.cpMin), ItalicAt(document, cell.cpMin + 2));
    long undone = 0;
    Check(document->Undo(1, &undone));
    printf("  Undo italic: steps=%ld paragraph=%ld cell=%ld\n", undone,
        ItalicAt(document, before.cpMin + 2), ItalicAt(document, cell.cpMin));

    const auto original = ReadDocument(document);
    selection = SetSeparatedSelection(document, before, cell);
    SendMessageW(editor, WM_CHAR, L'X', 1);
    const auto typed = ReadDocument(document);
    printf("  WM_CHAR X: changed=%d paragraph retained=%d cell prefix retained=%d length delta=%lld\n",
        typed != original, typed.find(L"Trước bảng") != std::wstring::npos,
        typed.find(L"A1 Tiếng Việt") != std::wstring::npos,
        static_cast<long long>(typed.size()) - static_cast<long long>(original.size()));
    Check(document->Undo(1, &undone));
    printf("  Undo typing: steps=%ld restored text=%d\n", undone, ReadDocument(document) == original);
    PrintSelection("Selection after undo", selection.Get(), S_OK);

    selection = SetSeparatedSelection(document, before, cell);
    SendMessageW(editor, WM_CLEAR, 0, 0);
    const auto deleted = ReadDocument(document);
    printf("  WM_CLEAR: paragraph retained=%d cell prefix retained=%d length delta=%lld\n",
        deleted.find(L"Trước bảng") != std::wstring::npos, deleted.find(L"A1 Tiếng Việt") != std::wstring::npos,
        static_cast<long long>(deleted.size()) - static_cast<long long>(original.size()));
    Check(document->Undo(1, &undone));
    printf("  Undo deletion: steps=%ld restored text=%d\n", undone, ReadDocument(document) == original);
    PrintSelection("Selection after deletion undo", selection.Get(), S_OK);
}

static void ComparePointerSelection(HWND editor, ITextDocument* document, long anchor, long active)
{
    ComPtr<ITextSelection> selection;
    ComPtr<ITextRange> start;
    ComPtr<ITextRange> end;
    Check(document->GetSelection(&selection));
    Check(document->Range(anchor, anchor, &start));
    Check(document->Range(active, active, &end));
    long startX = 0;
    long startY = 0;
    long endX = 0;
    long endY = 0;
    Check(start->GetPoint(tomStart | tomClientCoord | TA_BASELINE, &startX, &startY));
    Check(end->GetPoint(tomStart | tomClientCoord | TA_BASELINE, &endX, &endY));
    printf("Pointer messages: target %ld..%ld from (%ld,%ld) to (%ld,%ld)\n",
        anchor, active, startX, startY, endX, endY);
    const auto first = MAKELPARAM(startX, startY - 2);
    const auto last = MAKELPARAM(endX, endY - 2);
    SendMessageW(editor, EM_SETEDITSTYLEEX, SES_EX_USEMOUSEWPARAM, SES_EX_USEMOUSEWPARAM);
    Check(selection->SetRange(0, 0));
    SendMessageW(editor, WM_LBUTTONDOWN, MK_LBUTTON, first);
    PrintSelection("After WM_LBUTTONDOWN", selection.Get(), S_OK);
    SendMessageW(editor, WM_MOUSEMOVE, MK_LBUTTON, last);
    SendMessageW(editor, WM_LBUTTONUP, 0, last);
    PrintSelection("After drag", selection.Get(), S_OK);
}

// Row and cell delimiters are excluded when projecting the directed selection.
using TextSpans = std::vector<CHARRANGE>;

static void ShadeRange(ITextDocument* document, CHARRANGE span, bool selected)
{
    ComPtr<ITextRange> range;
    ComPtr<ITextFont> font;
    Check(document->Range(span.cpMin, span.cpMax, &range));
    Check(range->GetFont(&font));
    long foreground = 0;
    if (selected) Check(font->GetForeColor(&foreground));
    const auto tint = foreground == RGB(255, 255, 255) ? RGB(16, 72, 118) : RGB(185, 219, 249);
    Check(font->SetBackColor(selected ? static_cast<long>(tint) : tomAutoColor));
}

static void ClearShading(ITextDocument* document, TextSpans& shaded)
{
    for (const auto& span : shaded)
        ShadeRange(document, span, false);
    shaded.clear();
}

static bool ProjectSelection(ITextDocument* document, const TextSpans& spans, long anchor, long active,
    bool* continuous = nullptr, TextSpans* shaded = nullptr)
{
    ComPtr<ITextSelection> selection;
    ComPtr<ITextRange2> selection2;
    Check(document->GetSelection(&selection));
    Check(selection.As(&selection2));
    if (shaded) ClearShading(document, *shaded);
    ClearSelection(selection.Get(), selection2.Get());
    const auto first = (std::min)(anchor, active);
    const auto last = (std::max)(anchor, active);
    TextSpans pieces;
    for (const auto& span : spans)
    {
        const auto start = (std::max)(first, span.cpMin);
        const auto end = (std::min)(last, span.cpMax);
        if (start < end)
            pieces.push_back({start, end});
    }
    const auto count = pieces.size();
    if (continuous)
    {
        *continuous = false;
        if (count > 1)
        {
            // Let Rich Edit's IME see a single selection whenever TOM accepts
            // both exact endpoints, including a whole table between paragraphs.
            long actualFirst = 0, actualLast = 0, flags = 0;
            if (SUCCEEDED(selection->SetRange(anchor, active)) &&
                SUCCEEDED(selection->GetStart(&actualFirst)) && SUCCEEDED(selection->GetEnd(&actualLast)) &&
                SUCCEEDED(selection->GetFlags(&flags)) && actualFirst == first && actualLast == last &&
                ((flags & tomSelStartActive) != 0) == (active < anchor))
            {
                *continuous = true;
                return true;
            }
            ClearSelection(selection.Get(), selection2.Get());
        }
    }
    if (count == 0)
    {
        Check(selection->SetRange(active, active));
        return true;
    }
    const size_t activeIndex = active > anchor ? count - 1 : 0;
    const auto activePiece = pieces[activeIndex];
    Check(selection->SetRange(active > anchor ? activePiece.cpMin : activePiece.cpMax,
        active > anchor ? activePiece.cpMax : activePiece.cpMin));
    for (size_t index = 0; index < count; ++index)
    {
        if (index == activeIndex) continue;
        if (!shaded)
            Check(selection2->AddSubrange(pieces[index].cpMin, pieces[index].cpMax, tomFalse));
        else
        {
            // TSF handles one real selection reliably. Paint the other pieces
            // in the view and retain the complete range in the editor model.
            ShadeRange(document, pieces[index], true);
            shaded->push_back(pieces[index]);
        }
    }
    if (shaded) return true;
    long actualCount = 0;
    Check(selection2->GetCount(&actualCount));
    printf("Logical anchor %ld, active %ld\n", anchor, active);
    for (size_t index = 0; index < count; ++index)
        printf("  expected span: %ld..%ld\n", pieces[index].cpMin, pieces[index].cpMax);
    PrintSelection("Projected spans", selection.Get(), S_OK);
    bool exact = actualCount == static_cast<long>(count);
    for (long index = 0; index < actualCount; ++index)
    {
        CHARRANGE piece{};
        Check(selection2->GetSubrange(index, &piece.cpMin, &piece.cpMax));
        if (std::none_of(pieces.begin(), pieces.end(), [piece](CHARRANGE expected) {
            return piece.cpMin == expected.cpMin && piece.cpMax == expected.cpMax;
        }))
            exact = false;
    }
    printf("  projected spans match: %d\n", exact);
    return exact;
}

static POINTL PointAt(ITextDocument* document, long cp)
{
    ComPtr<ITextRange> range;
    POINTL point{};
    Check(document->Range(cp, cp, &range));
    Check(range->GetPoint(tomStart | tomClientCoord | TA_BASELINE, &point.x, &point.y));
    point.y -= 2;
    return point;
}

struct PointerProjection
{
    ITextDocument* document;
    const TextSpans& spans;
    long anchor = -1;
    long active = -1;
    bool dragging = false;
    bool exact = false;
    std::string error;
    FILE* log = stdout;
    void (*changed)(void*) = nullptr;
    void* context = nullptr;
    bool preferContinuous = false;
    bool continuous = false;
    bool allowShading = true;
    TextSpans shaded;
};

static long MoveEndpoint(ITextDocument* document, const TextSpans& spans, long cp, long direction)
{
    for (size_t index = 0; index < spans.size(); ++index)
    {
        const auto span = spans[index];
        if (cp < span.cpMin || cp > span.cpMax)
            continue;
        if (direction < 0 && cp == span.cpMin)
            return index == 0 ? cp : spans[index - 1].cpMax;
        if (direction > 0 && cp == span.cpMax)
            return index + 1 == spans.size() ? cp : spans[index + 1].cpMin;
        ComPtr<ITextRange> range;
        long moved = 0;
        Check(document->Range(cp, cp, &range));
        Check(range->Move(tomCharacter, direction, &moved));
        Check(range->GetStart(&cp));
        return (std::clamp)(cp, span.cpMin, span.cpMax);
    }
    throw std::runtime_error("Endpoint outside fixture text spans");
}

static void ExtendSelection(PointerProjection& state, long direction)
{
    state.active = MoveEndpoint(state.document, state.spans, state.active, direction);
    state.exact = ProjectSelection(state.document, state.spans, state.anchor, state.active,
        state.preferContinuous ? &state.continuous : nullptr,
        state.preferContinuous && state.allowShading ? &state.shaded : nullptr);
}

static long NearestTextPosition(const TextSpans& spans, long position)
{
    auto nearest = position;
    auto distance = LONG_MAX;
    for (const auto& span : spans)
    {
        const auto candidate = (std::clamp)(position, span.cpMin, span.cpMax);
        const auto delta = std::abs(candidate - position);
        if (delta < distance)
        {
            nearest = candidate;
            distance = delta;
        }
        if (distance == 0 || span.cpMin > position)
            break;
    }
    return nearest;
}

static LRESULT CALLBACK ProjectDrag(HWND editor, UINT message, WPARAM keys, LPARAM position,
    UINT_PTR, DWORD_PTR reference)
{
    auto& state = *reinterpret_cast<PointerProjection*>(reference);
    if (message == WM_SETFOCUS || message == WM_KILLFOCUS)
    {
        fputs(message == WM_SETFOCUS ? "Projection focus gained\n" : "Projection focus lost\n", state.log);
        fflush(state.log);
    }
    const bool extend = message == WM_KEYDOWN && state.anchor >= 0 &&
        (keys == VK_LEFT || keys == VK_RIGHT) && GetKeyState(VK_SHIFT) < 0;
    if (message == WM_CAPTURECHANGED)
        state.dragging = false;
    if (!extend && message != WM_LBUTTONDOWN &&
        !(state.dragging && (message == WM_LBUTTONUP || (message == WM_MOUSEMOVE && (keys & MK_LBUTTON)))))
        return DefSubclassProc(editor, message, keys, position);
    try
    {
        if (extend)
        {
            ExtendSelection(state, keys == VK_LEFT ? -1 : 1);
            if (state.changed) state.changed(state.context);
            return 0;
        }
        POINTL point{GET_X_LPARAM(position), GET_Y_LPARAM(position)};
        const auto cp = NearestTextPosition(state.spans,
            static_cast<long>(SendMessageW(editor, EM_CHARFROMPOS, 0, reinterpret_cast<LPARAM>(&point))));
        if (message == WM_LBUTTONDOWN)
        {
            SetFocus(editor);
            SetCapture(editor);
            state.anchor = cp;
            state.dragging = true;
        }
        if (message == WM_LBUTTONDOWN || cp != state.active)
        {
            state.active = cp;
            state.exact = ProjectSelection(state.document, state.spans, state.anchor, state.active,
                state.preferContinuous ? &state.continuous : nullptr,
                state.preferContinuous && state.allowShading ? &state.shaded : nullptr);
        }
        if (message == WM_LBUTTONUP)
        {
            state.dragging = false;
            if (GetCapture() == editor)
                ReleaseCapture();
            fprintf(state.log, "Pointer selection %ld -> %ld | exact=%d | focus=%d\n",
                state.anchor, state.active, state.exact, GetFocus() == editor);
            fflush(state.log);
            if (state.changed) state.changed(state.context);
        }
    }
    catch (const std::exception& error)
    {
        state.error = error.what();
        state.dragging = false;
        if (GetCapture() == editor)
            ReleaseCapture();
    }
    return 0;
}

static void CompareLogicalProjection(HWND editor, ITextDocument* document, const TextSpans& spans)
{
    const auto before = spans.front().cpMin + 2;
    const auto cell = spans[1].cpMin + 2;
    const auto after = spans.back().cpMin + 2;
    PointerProjection state{document, spans, -1, -1, false, false, {}};
    if (!SetWindowSubclass(editor, ProjectDrag, 1, reinterpret_cast<DWORD_PTR>(&state)))
        throw std::runtime_error("SetWindowSubclass");
    try
    {
        for (const auto [anchor, active] : std::array<CHARRANGE, 4>{
            {{before, cell}, {cell, before}, {cell, after}, {after, cell}}
        })
        {
            const auto first = PointAt(document, anchor);
            const auto last = PointAt(document, active);
            const auto firstPosition = MAKELPARAM(first.x, first.y);
            const auto lastPosition = MAKELPARAM(last.x, last.y);
            SendMessageW(editor, WM_LBUTTONDOWN, MK_LBUTTON, firstPosition);
            SendMessageW(editor, WM_MOUSEMOVE, MK_LBUTTON, lastPosition);
            SendMessageW(editor, WM_LBUTTONUP, 0, lastPosition);
            if (!state.error.empty())
                throw std::runtime_error(state.error);
            if (state.anchor != anchor || state.active != active || !state.exact)
                throw std::runtime_error("Routed drag did not project the exact endpoints");
            printf("  Routed drag kept anchor %ld and active %ld.\n", state.anchor, state.active);
        }
    }
    catch (...)
    {
        RemoveWindowSubclass(editor, ProjectDrag, 1);
        throw;
    }
    RemoveWindowSubclass(editor, ProjectDrag, 1);
}

static void CompareKeyboardProjection(ITextDocument* document, const TextSpans& spans)
{
    const long before = spans[0].cpMin + 2;
    const long cell = spans[1].cpMin + 2;
    const long after = spans.back().cpMin + 2;
    // Drive the same extension logic as WM_KEYDOWN without altering desktop key state.
    for (const auto [anchor, target] : std::array<CHARRANGE, 4>{
        {{before, cell}, {cell, before}, {cell, after}, {after, cell}}
    })
    {
        PointerProjection state{document, spans, anchor, anchor, false, true, {}};
        const long direction = target > anchor ? 1 : -1;
        for (long step = 0; state.active != target && step < 64; ++step)
        {
            ExtendSelection(state, direction);
            if (!state.exact)
                throw std::runtime_error("Logical Shift+Arrow lost a text span");
        }
        if (state.active != target)
            throw std::runtime_error("Logical Shift+Arrow missed the requested endpoint");
        printf("  Logical Shift+Arrow kept anchor %ld and reached %ld.\n", anchor, target);
    }
    const auto emojiEnd = spans[1].cpMax;
    if (MoveEndpoint(document, spans, emojiEnd, -1) != emojiEnd - 2)
        throw std::runtime_error("Logical Shift+Left split the emoji's UTF-16 surrogate pair");
    puts("  Logical Shift+Left crossed the emoji as one character.");
}

static void CompareDetachedProjection(ITextDocument* document, CHARRANGE cell, CHARRANGE after)
{
    ComPtr<ITextSelection> selection;
    ComPtr<ITextRange2> selection2;
    ComPtr<ITextRange> detached;
    ComPtr<ITextRange2> detached2;
    Check(document->GetSelection(&selection));
    Check(selection.As(&selection2));
    ClearSelection(selection.Get(), selection2.Get());
    Check(document->Range(cell.cpMin + 2, cell.cpMax, &detached));
    Check(detached.As(&detached2));
    PrintRange("Detached cell suffix", detached.Get(), S_OK);
    PrintSelection("Cell suffix alone", selection.Get(), selection->SetRange(cell.cpMin + 2, cell.cpMax));
    const auto result = detached2->AddSubrange(after.cpMin, after.cpMin + 2, tomFalse);
    printf("  Detached AddSubrange: 0x%08lX\n", result);
    if (SUCCEEDED(result))
        PrintSelection("Select detached multirange", selection.Get(), detached->Select());
}

static void CompareGroupedReplacement(HWND editor, ITextDocument* document, const TextSpans& spans)
{
    const long anchor = spans[0].cpMin + 2;
    const long active = spans[1].cpMin + 2;
    const auto original = ReadDocument(document);
    if (!ProjectSelection(document, spans, anchor, active))
        throw std::runtime_error("Grouped replacement could not project selection");
    ComPtr<ITextSelection> selection;
    Check(document->GetSelection(&selection));
    Check(document->BeginEditCollection());
    SendMessageW(editor, WM_CLEAR, 0, 0);
    const auto collapse = selection->SetRange(anchor, anchor);
    SendMessageW(editor, WM_CHAR, L'X', 1);
    Check(document->EndEditCollection());
    Check(collapse);
    const auto replaced = ReadDocument(document);
    if (replaced.find(L"TrX") != 0 || replaced.find(L"A1 Tiếng Việt") != std::wstring::npos ||
        replaced.size() + 9 != original.size())
        throw std::runtime_error("Grouped replacement did not edit the exact spans");
    long steps = 0;
    Check(document->Undo(1, &steps));
    if (steps != 1 || ReadDocument(document) != original ||
        !ProjectSelection(document, spans, anchor, active))
        throw std::runtime_error("Grouped replacement undo did not restore the text and exact spans");
    puts("  App-owned replacement cleared both spans, inserted at the start, and undid in one step.");
}

static std::array<CHARRANGE, 2> FindEmbeddedSpans(HWND editor, ITextDocument* document)
{
    const auto original = ReadDocument(document);
    const auto picture = original.find(L'\uFFFC');
    const auto link = Find(editor, L"Thẻ liên kết");
    const auto linkInstruction = original.rfind(L"HYPERLINK", static_cast<size_t>(link.cpMin));
    if (picture == std::wstring::npos || linkInstruction == std::wstring::npos)
        throw std::runtime_error("Expected native picture and hyperlink in the fixture");

    return {{
        {static_cast<long>(picture), static_cast<long>(picture + 1)},
        {static_cast<long>(linkInstruction), link.cpMax},
    }};
}

static void CompareEmbeddedDeletion(HWND editor, ITextDocument* document)
{
    const auto original = ReadDocument(document);
    const auto atoms = FindEmbeddedSpans(editor, document);
    ComPtr<ITextSelection> selection;
    ComPtr<ITextRange2> selection2;
    Check(document->GetSelection(&selection));
    Check(selection.As(&selection2));
    for (const auto atom : atoms)
    {
        ClearSelection(selection.Get(), selection2.Get());
        Check(selection->SetRange(atom.cpMin, atom.cpMax));
        long start = 0, end = 0;
        Check(selection->GetStart(&start));
        Check(selection->GetEnd(&end));
        if (start != atom.cpMin || end != atom.cpMax)
            throw std::runtime_error("Native selection expanded outside the embedded object");
        SendMessageW(editor, WM_CLEAR, 0, 0);
        auto expected = original;
        expected.erase(atom.cpMin, atom.cpMax - atom.cpMin);
        if (ReadDocument(document) != expected)
            throw std::runtime_error("Deleting the embedded object changed neighboring text");
        long steps = 0;
        Check(document->Undo(1, &steps));
        if (steps != 1 || ReadDocument(document) != original)
            throw std::runtime_error("Native undo did not restore the embedded object");
    }
    puts("  Native picture and hyperlink each selected, deleted, and restored as one object.");
}

#include "NativeRichEditRustProbe.h"

#ifdef NOTES_EMBEDDED_PROBE
static void CheckEmbedBatch(HWND editor, ITextDocument* document, const std::string& fixture,
    const wchar_t* dll, const wchar_t* directory, const wchar_t* png)
{
    OfflineProbe store(dll, directory);
    auto create = Request(L"create_note");
    Put(create, L"folder", std::wstring(L"inbox"));
    const std::wstring target = store.Send(create).GetString().c_str();
    const std::wstring note = store.Send(create).GetString().c_str();
    const auto initial = OpenFixtureNote(store, note);
    const std::wstring first = initial.GetNamedArray(L"blocks").GetObjectAt(0).GetNamedString(L"id").c_str();
    auto image = Request(L"paste_image");
    Put(image, L"revision", 0);
    Put(image, L"id", first);
    Put(image, L"start", 0);
    Put(image, L"end", 0);
    Put(image, L"png", std::wstring(png));
    store.Send(image);
    const auto withImage = OpenFixtureNote(store, note).GetNamedArray(L"blocks");
    const std::wstring imageId = withImage.GetObjectAt(1).GetNamedString(L"id").c_str();
    const std::wstring afterImage = withImage.GetObjectAt(2).GetNamedString(L"id").c_str();

    const auto apply = [&](long revision, const JsonArray& operations) {
        auto request = Request(L"apply");
        JsonObject batch;
        Put(batch, L"revision", revision);
        batch.Insert(L"operations", operations);
        request.Insert(L"batch", batch);
        const auto result = store.Send(request).GetObject();
        if (result.GetNamedNumber(L"revision") != revision + 1)
            throw std::runtime_error("Unexpected embedded edit revision");
        return result.GetNamedArray(L"patches");
    };
    auto link = JsonObject::Parse(LR"({"id":"probe-link","kind":"note_link","label":"Thẻ liên kết"})");
    Put(link, L"note_id", target);
    auto insert = Request(L"insert_at");
    Put(insert, L"id", afterImage);
    Put(insert, L"start", 0);
    Put(insert, L"end", 0);
    Put(insert, L"tail_id", std::wstring(L"probe-tail"));
    insert.Insert(L"block", link);
    JsonArray seed;
    const auto original = ReadDocument(document);
    const auto atoms = FindEmbeddedSpans(editor, document);
    seed.Append(Replacement(first, 0, 0, TextAt(document, Find(editor, L"Trước bảng"))));
    seed.Append(insert);
    seed.Append(Replacement(L"probe-tail", 0, 0, TextAt(document, Find(editor, L"Sau bảng"))));
    apply(1, seed);
    const auto seeded = OpenFixtureNote(store, note).GetNamedArray(L"blocks");

    const std::array<std::wstring, 2> ids{imageId, L"probe-link"};
    ComPtr<ITextSelection> selection;
    ComPtr<ITextRange2> selection2;
    Check(document->GetSelection(&selection));
    Check(selection.As(&selection2));
    const auto selectEmbeds = [&] {
        ClearSelection(selection.Get(), selection2.Get());
        Check(selection->SetRange(atoms[0].cpMin, atoms[0].cpMax));
        Check(selection2->AddSubrange(atoms[1].cpMin, atoms[1].cpMax, tomTrue));
        long count = 0;
        Check(selection2->GetCount(&count));
        if (count != static_cast<long>(atoms.size()))
            throw std::runtime_error("TOM2 did not select both embedded blocks");
        JsonArray removals;
        for (long index = 0; index < count; ++index)
        {
            long start = 0, end = 0;
            Check(selection2->GetSubrange(index, &start, &end));
            const auto found = std::find_if(atoms.begin(), atoms.end(), [&](CHARRANGE atom) {
                return start == atom.cpMin && end == atom.cpMax;
            });
            if (found == atoms.end())
                throw std::runtime_error("TOM2 embedded selection included adjacent text");
            auto remove = Request(L"remove_embed");
            Put(remove, L"id", ids[found - atoms.begin()]);
            removals.Append(remove);
        }
        return removals;
    };
    const auto removals = selectEmbeds();
    const auto patches = apply(2, removals);
    for (const auto& id : ids)
    {
        bool deleted = false;
        for (const auto& value : patches)
        {
            const auto patch = value.GetObject();
            deleted |= patch.GetNamedString(L"type") == L"delete" && patch.GetNamedString(L"id") == id;
        }
        if (!deleted)
            throw std::runtime_error("Missing Rust delete patch for selected embed");
    }
    SendMessageW(editor, WM_CLEAR, 0, 0);
    auto expected = original;
    for (auto index = atoms.rbegin(); index != atoms.rend(); ++index)
        expected.erase(index->cpMin, index->cpMax - index->cpMin);
    if (ReadDocument(document) != expected)
        throw std::runtime_error("Native delete changed text outside the two embedded spans");
    const auto verifyPersisted = [&](long revision) {
        OfflineProbe reopened(dll, directory);
        const auto snapshot = OpenFixtureNote(reopened, note);
        if (snapshot.GetNamedNumber(L"revision") != revision)
            throw std::runtime_error("Reopened note did not retain embedded edit revision");
        return snapshot.GetNamedArray(L"blocks");
    };
    const auto deleted = verifyPersisted(3);
    if (deleted.Size() != 3 || deleted.GetObjectAt(0).Stringify() != seeded.GetObjectAt(0).Stringify() ||
        deleted.GetObjectAt(1).Stringify() != seeded.GetObjectAt(2).Stringify() ||
        deleted.GetObjectAt(2).Stringify() != seeded.GetObjectAt(4).Stringify())
        throw std::runtime_error("Reopening did not preserve the surrounding Rust blocks");
    auto undo = Request(L"history");
    Put(undo, L"revision", 3);
    undo.Insert(L"redo", JsonValue::CreateBooleanValue(false));
    const auto restored = store.Send(undo).GetObject();
    if (restored.GetNamedNumber(L"revision") != 4 || verifyPersisted(4).Stringify() != seeded.Stringify())
        throw std::runtime_error("Rust undo did not restore the exact image, link, and neighboring blocks");
    for (const auto index : {1u, 3u})
    {
        bool upserted = false;
        for (const auto& value : restored.GetNamedArray(L"patches"))
        {
            const auto patch = value.GetObject();
            upserted |= patch.GetNamedString(L"type") == L"upsert" && patch.GetNamedNumber(L"index") == index &&
                patch.GetNamedObject(L"block").Stringify() == seeded.GetObjectAt(index).Stringify();
        }
        if (!upserted)
            throw std::runtime_error("Rust undo patch omitted a restored embedded block");
    }
    auto imagePath = Request(L"image_path");
    Put(imagePath, L"id", seeded.GetObjectAt(1).GetNamedString(L"attachment_id").c_str());
    if (!std::filesystem::is_regular_file(std::wstring(store.Send(imagePath).GetString().c_str())))
        throw std::runtime_error("Restored image bytes were unavailable");
    LoadFixture(editor, fixture);
    if (ReadDocument(document) != original)
        throw std::runtime_error("Reload after undo did not restore the native objects");
    if (selectEmbeds().Stringify() != removals.Stringify())
        throw std::runtime_error("Undo did not restore the selected object IDs");
    ClearSelection(selection.Get(), selection2.Get());
    Check(selection->SetRange(0, 0));
}

struct EmbeddedProjection
{
    const HWND parent;
    const HWND editor;
    const std::string fixture;
    const ComPtr<ITextDocument> document;
    const TextSpans spans;
    OfflineProbe store;
    RustProbe state;
    FILE* log = nullptr;
    EmbeddedProjection(HWND editor, const std::string& fixture, const wchar_t* dll,
        const wchar_t* directory, FILE* output)
        : parent(GetParent(editor)), editor(editor), fixture(fixture), document(OpenDocument(editor)),
          spans{Find(editor, L"Trước bảng"), Find(editor, L"A1 Tiếng Việt 😀"), Find(editor, L"A2"),
                Find(editor, L"B1"), Find(editor, L"B2"), Find(editor, L"Sau bảng")},
          store(dll, directory), state(parent, editor, document.Get(), spans, this->fixture, store, true, true, output) {}
    ~EmbeddedProjection()
    {
        RemoveWindowSubclass(editor, RustProbeKeys, 2);
        RemoveWindowSubclass(editor, ProjectDrag, 1);
        RemoveWindowSubclass(parent, RustProbeWindow, 1);
        if (log)
        {
            fflush(log);
            fclose(log);
        }
    }
};

extern "C" __declspec(dllexport) void* AttachProjection(HWND editor, const char* bytes, int count,
    const wchar_t* dll, const wchar_t* directory, const wchar_t* png, const wchar_t* log)
{
    auto* output = _wfsopen(log, L"w", _SH_DENYWR);
    if (!output)
        return nullptr;
    try
    {
        const std::string fixture(bytes, count);
        LoadFixture(editor, fixture);
        const auto document = OpenDocument(editor);
        CheckEmbedBatch(editor, document.Get(), fixture, dll, directory, png);
        fputs("Rust embed PASS: TOM2 image + note_link, one batch 2 -> 3, reopen, one undo 3 -> 4, upserts, reopen, PNG and selection restored.\n", output);
        SendMessageW(editor, EM_SETEDITSTYLE, SES_USECTF, SES_USECTF);
        SendMessageW(editor, EM_SETEVENTMASK, 0, ENM_STARTCOMPOSITION | ENM_ENDCOMPOSITION);
        auto projection = std::make_unique<EmbeddedProjection>(editor, fixture, dll, directory, output);
        projection->state.Seed();
        if (!SetWindowSubclass(projection->parent, RustProbeWindow, 1, reinterpret_cast<DWORD_PTR>(&projection->state)) ||
            !SetWindowSubclass(editor, ProjectDrag, 1, reinterpret_cast<DWORD_PTR>(&projection->state.pointer)) ||
            !SetWindowSubclass(editor, RustProbeKeys, 2, reinterpret_cast<DWORD_PTR>(&projection->state)))
            throw std::runtime_error("Attach TOM2 projection");
        const auto start = projection->spans[0].cpMin + 2;
        projection->state.Select(start, start);
        projection->state.Report(L"WinUI embedded probe ready for keyboard and Telex");
        projection->log = output;
        fflush(output);
        return projection.release();
    }
    catch (const std::exception& error)
    {
        fprintf(output, "%s\n", error.what());
    }
    catch (const winrt::hresult_error& error)
    {
        fprintf(output, "%s\n", winrt::to_string(error.message()).c_str());
    }
    fclose(output);
    return nullptr;
}

extern "C" __declspec(dllexport) void DetachProjection(void* projection)
{
    delete static_cast<EmbeddedProjection*>(projection);
}

enum class CanvasCommand
{
    Insert, Undo, Redo, DeleteForward, DeleteBackward, ImeStart, ImeCommit, ImeCancel, ImeTrace, Copy, Paste,
    SelectionChanged, Enter, SoftEnter, Tab, BackTab, Shortcut, Cut, OpenLink, ToggleChecklist,
    TablePointerMoved, TablePointerLeft, TablePointerReset,
    TableResizeHitTest, TableResizeStart, TableResizeMove, TableResizeEnd, TableResizeCancel
};
using CanvasEdit = BOOL (CALLBACK*)(CanvasCommand command, long anchor, long active, const wchar_t* text);

struct LibraryCanvas
{
    HWND editor;
    ComPtr<ITextDocument> document;
    TextSpans spans;
    PointerProjection pointer;
    CanvasEdit edit;
    wchar_t highSurrogate = 0;
    LPARAM clickStart = 0;
    bool plainClick = false;
    bool trackingTablePointer = false;
    bool resizingTable = false;
    std::wstring baseline;
    CHARRANGE composingSelection{};
    CHARRANGE draftRange{};
    bool composing = false;
    bool staged = false;
    bool telexComposition = false;
    bool complete = false;
    bool cancel = false;
    bool addSpace = false;
    const bool diagnostics;
    HHOOK keyHook = nullptr;
    inline static thread_local LibraryCanvas* inputOwner = nullptr;
    static constexpr UINT FinishIme = WM_APP + 34;

    LibraryCanvas(HWND editor, CanvasEdit edit, bool diagnostics)
        : editor(editor), document(OpenDocument(editor)),
          pointer{document.Get(), spans, -1, -1, false, false, {}}, edit(edit), diagnostics(diagnostics)
    {
        pointer.changed = [](void* context) {
            static_cast<LibraryCanvas*>(context)->Dispatch(CanvasCommand::SelectionChanged);
        };
        pointer.context = this;
        pointer.preferContinuous = true;
    }

    bool Dispatch(CanvasCommand command, const wchar_t* text = L"") const
    {
        return edit(command, pointer.anchor, pointer.active, text) != FALSE;
    }

    ~LibraryCanvas()
    {
        if (keyHook)
            UnhookWindowsHookEx(keyHook);
        if (inputOwner == this)
            inputOwner = nullptr;
        RemoveWindowSubclass(editor, ProjectDrag, 1);
        RemoveWindowSubclass(editor, WindowProc, 2);
        RemoveWindowSubclass(GetParent(editor), ParentProc, 4);
    }

    void Select(long anchor, long active)
    {
        pointer.anchor = anchor;
        pointer.active = active;
        pointer.exact = ProjectSelection(document.Get(), spans, anchor, active, &pointer.continuous,
            pointer.allowShading ? &pointer.shaded : nullptr);
    }

    void ReadSelection()
    {
        ClearShading(document.Get(), pointer.shaded);
        ComPtr<ITextSelection> selection;
        long start = 0, end = 0, flags = 0;
        if (FAILED(document->GetSelection(&selection)) || FAILED(selection->GetStart(&start)) ||
            FAILED(selection->GetEnd(&end)) || FAILED(selection->GetFlags(&flags)))
            return;
        pointer.anchor = (flags & tomSelStartActive) != 0 ? end : start;
        pointer.active = (flags & tomSelStartActive) != 0 ? start : end;
        pointer.continuous = true;
    }

    bool BeginIme(bool stage)
    {
        if (composing)
            return true;
        const auto anchor = pointer.anchor;
        const auto active = pointer.active;
        if (!edit(CanvasCommand::ImeStart, anchor, active, L""))
            return false;
        composing = true;
        composingSelection = {anchor, active};
        const auto first = (std::min)(anchor, active);
        const auto last = (std::max)(anchor, active);
        draftRange = {first, first};
        if (first != last && pointer.continuous)
            draftRange = {first, last};
        else if (first != last)
        {
            // TSF edits only the active native subrange. Keep the directed
            // logical selection separately for the Rust edit on completion.
            for (const auto& span : spans)
            {
                const auto start = (std::max)(first, span.cpMin);
                const auto end = (std::min)(last, span.cpMax);
                if (start >= end)
                    continue;
                draftRange = {start, end};
                if (anchor > active)
                    break;
            }
        }
        staged = stage;
        telexComposition = stage;
        if (!telexComposition)
            TelexProfileStatus(false, telexComposition);
        complete = cancel = addSpace = false;
        if (staged)
        {
            const auto at = draftRange.cpMin;
            draftRange = {at, at};
            Select(at, at);
            SetTextAt(document.Get(), {at, at}, L"  ");
            Select(at + 1, at + 1);
        }
        return true;
    }

    void Trace(const wchar_t* message)
    {
        if (diagnostics)
            edit(CanvasCommand::ImeTrace, composingSelection.cpMin, composingSelection.cpMax, message);
    }

    void ImeStarted()
    {
        if (BeginIme(false))
        {
            Trace(L"IME start");
            return;
        }
        // A native service can start before the window procedure sees its key.
        // Discard that draft if the selection cannot map to one editable span.
        composingSelection = {pointer.anchor, pointer.active};
        composing = complete = cancel = true;
        staged = telexComposition = addSpace = false;
    }

    void NoteCompletionKey(WPARAM key)
    {
        if (composing && (key == VK_ESCAPE || key == VK_RETURN || key == VK_SPACE))
        {
            complete = true;
            cancel = cancel || key == VK_ESCAPE;
            addSpace = key == VK_SPACE;
        }
    }

    void PrepareTelex(WPARAM key)
    {
        if (composing || (pointer.anchor != pointer.active && (pointer.continuous || !pointer.shaded.empty())) ||
            key < 'A' || key > 'Z' || GetKeyState(VK_CONTROL) < 0 ||
            GetKeyState(VK_MENU) < 0)
            return;
        bool telex = false;
        TelexProfileStatus(false, telex);
        if (telex)
            BeginIme(true);
    }

    static LRESULT CALLBACK ReadInputMessage(int code, WPARAM removal, LPARAM data)
    {
        // Observe this canvas's completion keys before TSF can consume them.
        if (code == HC_ACTION && removal == PM_REMOVE && inputOwner)
        {
            const auto message = reinterpret_cast<MSG*>(data);
            if (message->hwnd == inputOwner->editor && message->message == WM_KEYDOWN)
            {
                const auto key = message->wParam == VK_PROCESSKEY ? ImmGetVirtualKey(message->hwnd) : message->wParam;
                inputOwner->NoteCompletionKey(key);
            }
        }
        return CallNextHookEx(nullptr, code, removal, data);
    }

    void RequestFinish(bool discard, bool space = false)
    {
        complete = true;
        cancel = discard;
        addSpace = space;
        const auto context = ImmGetContext(editor);
        if (context)
        {
            ImmNotifyIME(context, NI_COMPOSITIONSTR, discard ? CPS_CANCEL : CPS_COMPLETE, 0);
            ImmReleaseContext(editor, context);
        }
        PostMessageW(editor, FinishIme, 0, 0);
    }

    void SettleIme()
    {
        if (!composing || (telexComposition && !complete))
            return;
        const auto selection = composingSelection;
        if (cancel)
        {
            composing = false;
            edit(CanvasCommand::ImeCancel, selection.cpMin, selection.cpMax, L"");
            return;
        }
        const auto [first, last] = draftRange;
        const auto before = staged ? baseline.substr(0, first) + L" " : baseline.substr(0, first);
        const auto after = staged ? L" " + baseline.substr(first) : baseline.substr(last);
        const auto incoming = ReadDocument(document.Get());
        const bool valid = (staged || incoming != baseline) && incoming.size() >= before.size() + after.size() &&
            incoming.starts_with(before) && incoming.ends_with(after);
        auto text = valid ? incoming.substr(before.size(), incoming.size() - before.size() - after.size()) : L"";
        // A staged Telex word can turn out to be ordinary letters. Preserve those
        // on a normal completion, and discard all view changes on Escape.
        if (addSpace && valid && !text.ends_with(L" "))
            text += L" ";
        const auto command = !valid || text.empty() ? CanvasCommand::ImeCancel : CanvasCommand::ImeCommit;
        composing = false;
        edit(command, selection.cpMin, selection.cpMax, text.c_str());
    }

    static LRESULT CALLBACK ParentProc(HWND parent, UINT message, WPARAM key, LPARAM position,
        UINT_PTR, DWORD_PTR reference)
    {
        auto& canvas = *reinterpret_cast<LibraryCanvas*>(reference);
        if (message == WM_NOTIFY && position)
        {
            const auto notification = reinterpret_cast<NMHDR*>(position);
            if (notification->hwndFrom == canvas.editor)
            {
                try
                {
                    if (notification->code == EN_STARTCOMPOSITION)
                        canvas.ImeStarted();
                    if (notification->code == EN_ENDCOMPOSITION && canvas.composing)
                    {
                        const auto details = reinterpret_cast<ENDCOMPOSITIONNOTIFY*>(position);
                        if ((details->dwCode & ECN_ENDCOMPOSITION) != 0)
                        {
                            if (GetAsyncKeyState(VK_ESCAPE) < 0)
                                canvas.NoteCompletionKey(VK_ESCAPE);
                            canvas.Trace(L"IME end");
                            PostMessageW(canvas.editor, FinishIme, 0, 0);
                        }
                    }
                }
                catch (...) { if (canvas.composing) canvas.RequestFinish(true); }
            }
        }
        return DefSubclassProc(parent, message, key, position);
    }

    static LRESULT CALLBACK WindowProc(HWND editor, UINT message, WPARAM key, LPARAM position,
        UINT_PTR, DWORD_PTR reference)
    {
        auto& canvas = *reinterpret_cast<LibraryCanvas*>(reference);
        if (canvas.resizingTable)
        {
            const bool moved = message == WM_MOUSEMOVE;
            if (moved && canvas.edit(CanvasCommand::TableResizeMove, GET_X_LPARAM(position), GET_Y_LPARAM(position), L""))
                return 0;
            const bool released = message == WM_LBUTTONUP;
            if (moved || released || message == WM_CAPTURECHANGED || message == WM_CANCELMODE ||
                (message == WM_KEYDOWN && key == VK_ESCAPE))
            {
                canvas.resizingTable = false;
                if (GetCapture() == editor) ReleaseCapture();
                canvas.edit(released ? CanvasCommand::TableResizeEnd : CanvasCommand::TableResizeCancel,
                    GET_X_LPARAM(position), GET_Y_LPARAM(position), L"");
                return 0;
            }
        }
        if (message == WM_SETCURSOR && LOWORD(position) == HTCLIENT)
        {
            POINT pointer{};
            if (canvas.resizingTable || (GetCursorPos(&pointer) && ScreenToClient(editor, &pointer) &&
                canvas.edit(CanvasCommand::TableResizeHitTest, pointer.x, pointer.y, L"")))
            {
                SetCursor(LoadCursor(nullptr, IDC_SIZEWE));
                return TRUE;
            }
        }
        if (message == WM_LBUTTONDOWN && (key & (MK_CONTROL | MK_SHIFT)) == 0 &&
            canvas.edit(CanvasCommand::TableResizeStart, GET_X_LPARAM(position), GET_Y_LPARAM(position), L""))
        {
            canvas.resizingTable = true;
            SetFocus(editor);
            SetCapture(editor);
            SetCursor(LoadCursor(nullptr, IDC_SIZEWE));
            return 0;
        }
        if (message == WM_MOUSEMOVE && (key & (MK_LBUTTON | MK_RBUTTON | MK_MBUTTON)) == 0 &&
            !canvas.composing && canvas.pointer.allowShading)
        {
            if (!canvas.trackingTablePointer)
            {
                TRACKMOUSEEVENT tracking{sizeof(tracking), TME_LEAVE, editor, 0};
                canvas.trackingTablePointer = TrackMouseEvent(&tracking) != FALSE;
            }
            canvas.edit(CanvasCommand::TablePointerMoved, GET_X_LPARAM(position), GET_Y_LPARAM(position), L"");
        }
        if (message == WM_MOUSELEAVE)
        {
            canvas.trackingTablePointer = false;
            canvas.Dispatch(CanvasCommand::TablePointerLeft);
        }
        if (message == WM_LBUTTONDOWN || message == WM_RBUTTONDOWN || message == WM_MOUSEWHEEL ||
            message == WM_MOUSEHWHEEL || message == WM_VSCROLL || message == WM_HSCROLL ||
            message == WM_KEYDOWN || message == WM_IME_STARTCOMPOSITION)
            canvas.Dispatch(CanvasCommand::TablePointerReset);
        if (message == EM_SETREADONLY)
        {
            canvas.pointer.allowShading = key == FALSE;
            if (!canvas.pointer.allowShading && !canvas.pointer.shaded.empty())
            {
                try { ClearShading(canvas.document.Get(), canvas.pointer.shaded); }
                catch (...) { canvas.pointer.shaded.clear(); }
            }
        }
        if (message == WM_CLEAR || message == WM_UNDO)
            return 0;
        if (message == WM_COPY || message == WM_PASTE || message == WM_CUT)
        {
            if (!canvas.composing && (message == WM_PASTE || canvas.pointer.anchor != canvas.pointer.active))
                canvas.Dispatch(message == WM_COPY ? CanvasCommand::Copy :
                    message == WM_CUT ? CanvasCommand::Cut : CanvasCommand::Paste);
            return 0;
        }
        if (message == WM_LBUTTONDOWN && (key & MK_CONTROL) != 0 && !canvas.composing)
        {
            POINTL point{GET_X_LPARAM(position), GET_Y_LPARAM(position)};
            const auto cp = static_cast<long>(SendMessageW(editor, EM_CHARFROMPOS, 0, reinterpret_cast<LPARAM>(&point)));
            if (canvas.edit(CanvasCommand::OpenLink, cp, cp, L""))
                return 0;
        }
        try
        {
            if (message == FinishIme)
            {
                canvas.SettleIme();
                return 0;
            }
            if (message == WM_IME_STARTCOMPOSITION)
                canvas.ImeStarted();
            if (message == WM_IME_ENDCOMPOSITION && canvas.composing)
                PostMessageW(editor, FinishIme, 0, 0);
            if (message == WM_KEYDOWN)
            {
                const bool control = GetKeyState(VK_CONTROL) < 0 && GetKeyState(VK_MENU) >= 0;
                if (control && key == 'A' && !canvas.composing && !canvas.spans.empty())
                {
                    canvas.Select(canvas.spans.front().cpMin, canvas.spans.back().cpMax);
                    canvas.Dispatch(CanvasCommand::SelectionChanged);
                    return 0;
                }
                if (control && key == VK_INSERT && !canvas.composing)
                {
                    SendMessageW(editor, WM_COPY, 0, 0);
                    return 0;
                }
                if (control && !canvas.composing && (key == 'B' || key == 'I' || key == 'U' ||
                    key == 'F' || key == 'K' || key == 'N' || key == 'L'))
                {
                    const auto ch = static_cast<wchar_t>(key);
                    const wchar_t shortcut[]{GetKeyState(VK_SHIFT) < 0 ? L'+' : L'-', ch, L'\0'};
                    if (canvas.Dispatch(CanvasCommand::Shortcut, shortcut)) return 0;
                }
                if (canvas.diagnostics && key == VK_F6)
                {
                    bool active = false;
                    const auto report = TelexProfileStatus(true, active);
                    canvas.Trace(report.c_str());
                    return 0;
                }
                if (canvas.composing && (key == VK_ESCAPE || key == VK_RETURN || key == VK_SPACE))
                {
                    canvas.RequestFinish(key == VK_ESCAPE, key == VK_SPACE);
                    return 0;
                }
                canvas.PrepareTelex(key);
            }
            if (canvas.composing)
            {
                if (message == WM_KILLFOCUS || message == WM_LBUTTONDOWN)
                    canvas.RequestFinish(false);
                if (message == WM_LBUTTONDOWN || message == WM_LBUTTONUP || message == WM_MOUSEMOVE)
                    return 0;
                if (message == WM_CHAR && canvas.complete && (key == ' ' || key == '\r' || key == VK_ESCAPE))
                    return 0;
                return DefSubclassProc(editor, message, key, position);
            }
        }
        catch (...) { if (canvas.composing) canvas.RequestFinish(true); return 0; }
        if (message == WM_LBUTTONDOWN)
        {
            canvas.clickStart = position;
            canvas.plainClick = (key & (MK_CONTROL | MK_SHIFT)) == 0;
        }
        if (message == WM_LBUTTONUP && canvas.plainClick)
        {
            canvas.plainClick = false;
            const auto result = DefSubclassProc(editor, message, key, position);
            if (std::abs(GET_X_LPARAM(position) - GET_X_LPARAM(canvas.clickStart)) <= 3 &&
                std::abs(GET_Y_LPARAM(position) - GET_Y_LPARAM(canvas.clickStart)) <= 3)
            {
                POINTL point{GET_X_LPARAM(position), GET_Y_LPARAM(position)};
                const auto cp = static_cast<long>(SendMessageW(editor, EM_CHARFROMPOS, 0, reinterpret_cast<LPARAM>(&point)));
                canvas.edit(CanvasCommand::ToggleChecklist, cp, cp, L"");
            }
            return result;
        }
        if (message == WM_KEYDOWN)
        {
            const bool control = GetKeyState(VK_CONTROL) < 0;
            const bool shift = GetKeyState(VK_SHIFT) < 0;
            if (key == VK_TAB && !control && canvas.Dispatch(shift ? CanvasCommand::BackTab : CanvasCommand::Tab))
                return 0;
            if (control && (key == 'Z' || key == 'Y'))
            {
                canvas.edit(key == 'Z' ? CanvasCommand::Undo : CanvasCommand::Redo,
                    canvas.pointer.anchor, canvas.pointer.active, L"");
                return 0;
            }
            if (key == VK_DELETE)
            {
                canvas.edit(CanvasCommand::DeleteForward, canvas.pointer.anchor, canvas.pointer.active, L"");
                return 0;
            }
            if ((key == VK_LEFT || key == VK_RIGHT) && !control && GetKeyState(VK_SHIFT) >= 0)
            {
                try
                {
                    auto cp = canvas.pointer.active;
                    if (canvas.pointer.anchor != cp)
                        cp = key == VK_LEFT ? (std::min)(canvas.pointer.anchor, cp) : (std::max)(canvas.pointer.anchor, cp);
                    else
                        cp = MoveEndpoint(canvas.document.Get(), canvas.spans, cp, key == VK_LEFT ? -1 : 1);
                    canvas.Select(cp, cp);
                    canvas.Dispatch(CanvasCommand::SelectionChanged);
                }
                catch (const std::exception&) {}
                return 0;
            }
            if ((control && (key == VK_LEFT || key == VK_RIGHT)) || key == VK_HOME || key == VK_END ||
                key == VK_UP || key == VK_DOWN || key == VK_PRIOR || key == VK_NEXT)
            {
                const auto result = DefSubclassProc(editor, message, key, position);
                canvas.ReadSelection();
                canvas.Dispatch(CanvasCommand::SelectionChanged);
                return result;
            }
        }
        if (message == WM_CHAR)
        {
            const auto previous = canvas.highSurrogate;
            canvas.highSurrogate = 0;
            if (key == 3) // Ctrl+C arrives as ETX when Rich Edit has keyboard focus.
                SendMessageW(editor, WM_COPY, 0, 0);
            else if (key == 22)
                SendMessageW(editor, WM_PASTE, 0, 0);
            else if (key == 24)
                SendMessageW(editor, WM_CUT, 0, 0);
            else if (key == '\r')
                canvas.Dispatch(GetKeyState(VK_SHIFT) < 0 ? CanvasCommand::SoftEnter : CanvasCommand::Enter);
            else if (key == '\t')
                return 0;
            else if (key == 8)
                canvas.edit(CanvasCommand::DeleteBackward, canvas.pointer.anchor, canvas.pointer.active, L"");
            else if (key >= 0xD800 && key <= 0xDBFF)
                canvas.highSurrogate = static_cast<wchar_t>(key);
            else if (key >= 0xDC00 && key <= 0xDFFF)
            {
                if (previous)
                {
                    const wchar_t text[]{previous, static_cast<wchar_t>(key), L'\0'};
                    canvas.edit(CanvasCommand::Insert, canvas.pointer.anchor, canvas.pointer.active, text);
                }
            }
            else if (key >= 32 && key != 127)
            {
                const wchar_t text[]{static_cast<wchar_t>(key), L'\0'};
                canvas.edit(CanvasCommand::Insert, canvas.pointer.anchor, canvas.pointer.active, text);
            }
            return 0;
        }
        return DefSubclassProc(editor, message, key, position);
    }
};

extern "C" __declspec(dllexport) void* CreateLibraryCanvas(HWND editor, CanvasEdit edit, BOOL diagnostics)
{
    try
    {
        auto canvas = std::make_unique<LibraryCanvas>(editor, edit, diagnostics != FALSE);
        canvas->keyHook = SetWindowsHookExW(WH_GETMESSAGE, LibraryCanvas::ReadInputMessage, nullptr, GetCurrentThreadId());
        if (!canvas->keyHook)
            return nullptr;
        LibraryCanvas::inputOwner = canvas.get();
        SendMessageW(editor, EM_SETEDITSTYLE, SES_USECTF, SES_USECTF);
        SendMessageW(editor, EM_SETEVENTMASK, 0, ENM_STARTCOMPOSITION | ENM_ENDCOMPOSITION);
        if (!SetWindowSubclass(editor, ProjectDrag, 1, reinterpret_cast<DWORD_PTR>(&canvas->pointer)) ||
            !SetWindowSubclass(editor, LibraryCanvas::WindowProc, 2, reinterpret_cast<DWORD_PTR>(canvas.get())) ||
            !SetWindowSubclass(GetParent(editor), LibraryCanvas::ParentProc, 4, reinterpret_cast<DWORD_PTR>(canvas.get())))
            return nullptr;
        return canvas.release();
    }
    catch (...) { return nullptr; }
}

extern "C" __declspec(dllexport) BOOL LoadLibraryCanvas(void* handle, const char* bytes, int count,
    const wchar_t* marker, int segments, CHARRANGE* ranges)
{
    auto& canvas = *static_cast<LibraryCanvas*>(handle);
    try
    {
        POINT scroll{};
        SendMessageW(canvas.editor, EM_GETSCROLLPOS, 0, reinterpret_cast<LPARAM>(&scroll));
        SendMessageW(canvas.editor, EM_SETREADONLY, FALSE, 0);
        canvas.pointer.shaded.clear();
        LoadFixture(canvas.editor, std::string(bytes, count));
        const auto text = ReadDocument(canvas.document.Get());
        const std::wstring_view token(marker);
        TextSpans spans, markers;
        size_t offset = 0;
        for (int index = 0; index < segments; ++index)
        {
            const auto start = text.find(token, offset);
            const auto end = start == std::wstring::npos ? start : text.find(token, start + token.size());
            if (end == std::wstring::npos)
                return FALSE;
            markers.push_back({static_cast<long>(start), static_cast<long>(start + token.size())});
            markers.push_back({static_cast<long>(end), static_cast<long>(end + token.size())});
            const auto before = token.size() * size_t{2} * static_cast<size_t>(index);
            spans.push_back({static_cast<long>(start - before), static_cast<long>(end - before - token.size())});
            offset = end + token.size();
        }
        if (text.find(token, offset) != std::wstring::npos)
            return FALSE;
        for (auto mark = markers.rbegin(); mark != markers.rend(); ++mark)
            SetTextAt(canvas.document.Get(), *mark, L"");
        canvas.spans = std::move(spans);
        std::copy(canvas.spans.begin(), canvas.spans.end(), ranges);
        const auto first = canvas.spans.empty() ? 0 : canvas.spans[0].cpMin;
        canvas.Select(first, first);
        SendMessageW(canvas.editor, EM_SETSCROLLPOS, 0, reinterpret_cast<LPARAM>(&scroll));
        canvas.baseline = ReadDocument(canvas.document.Get());
        return TRUE;
    }
    catch (...) { return FALSE; }
}

extern "C" __declspec(dllexport) void SelectLibraryCanvas(void* handle, long anchor, long active)
{
    try { static_cast<LibraryCanvas*>(handle)->Select(anchor, active); }
    catch (...) {}
}

extern "C" __declspec(dllexport) BOOL ReplaceLibraryText(void* handle, int segment, long start, long end,
    const wchar_t* text, CHARRANGE* ranges)
{
    auto& canvas = *static_cast<LibraryCanvas*>(handle);
    try
    {
        const auto index = static_cast<size_t>(segment);
        const auto span = canvas.spans.at(index);
        if (canvas.composing || start < 0 || end < start || end > span.cpMax - span.cpMin)
            return FALSE;
        const CHARRANGE changed{span.cpMin + start, span.cpMin + end};
        const std::wstring_view replacement(text);
        auto expected = canvas.baseline;
        expected.replace(changed.cpMin, changed.cpMax - changed.cpMin, replacement);
        POINT scroll{};
        SendMessageW(canvas.editor, EM_GETSCROLLPOS, 0, reinterpret_cast<LPARAM>(&scroll));
        ClearShading(canvas.document.Get(), canvas.pointer.shaded);
        SetTextAt(canvas.document.Get(), changed, text);
        if (ReadDocument(canvas.document.Get()) != expected)
            return FALSE;
        const auto delta = static_cast<long>(replacement.size()) - (end - start);
        canvas.spans[index].cpMax += delta;
        for (size_t next = index + 1; next < canvas.spans.size(); ++next)
        {
            canvas.spans[next].cpMin += delta;
            canvas.spans[next].cpMax += delta;
        }
        canvas.baseline = std::move(expected);
        std::copy(canvas.spans.begin(), canvas.spans.end(), ranges);
        SendMessageW(canvas.editor, EM_SETSCROLLPOS, 0, reinterpret_cast<LPARAM>(&scroll));
        return TRUE;
    }
    catch (...) { return FALSE; }
}

extern "C" __declspec(dllexport) void CloseLibraryCanvas(void* handle)
{
    delete static_cast<LibraryCanvas*>(handle);
}

extern "C" __declspec(dllexport) BOOL GetLibraryCanvasSelection(void* handle, CHARRANGE* selection)
{
    const auto& pointer = static_cast<LibraryCanvas*>(handle)->pointer;
    *selection = {pointer.anchor, pointer.active};
    return pointer.exact;
}

extern "C" __declspec(dllexport) BOOL GetLibraryCanvasPoint(void* handle, long position, POINTL* point)
{
    try
    {
        *point = PointAt(static_cast<LibraryCanvas*>(handle)->document.Get(), position);
        return TRUE;
    }
    catch (...) { return FALSE; }
}

extern "C" __declspec(dllexport) long GetLibraryPositionAtPoint(void* handle, long x, long y)
{
    POINTL point{x, y};
    return static_cast<long>(SendMessageW(static_cast<LibraryCanvas*>(handle)->editor,
        EM_CHARFROMPOS, 0, reinterpret_cast<LPARAM>(&point)));
}

struct TableRowMetrics
{
    long textLeft, top, bottom;
};

extern "C" __declspec(dllexport) BOOL GetLibraryTableRowMetrics(void* handle, int first, int count, TableRowMetrics* metrics)
{
    auto& canvas = *static_cast<LibraryCanvas*>(handle);
    if (first < 0 || count <= 0 || static_cast<size_t>(first) + count > canvas.spans.size())
        return FALSE;

    ComPtr<ITextRange> range;
    const auto start = canvas.spans[first].cpMin;
    if (FAILED(canvas.document->Range(start, start, &range)) ||
        range->GetPoint(tomStart | tomClientCoord | tomAllowOffClient | TA_TOP, &metrics->textLeft, &metrics->top) != S_OK)
        return FALSE;

    metrics->bottom = metrics->top;
    for (int column = 0; column < count; ++column)
    {
        const auto end = canvas.spans[first + column].cpMax;
        long x{}, bottom{};
        if (SUCCEEDED(range->SetRange(end, end)) &&
            range->GetPoint(tomStart | tomClientCoord | tomAllowOffClient | TA_BOTTOM, &x, &bottom) == S_OK)
            metrics->bottom = (std::max)(metrics->bottom, bottom);
    }
    return metrics->bottom > metrics->top;
}

extern "C" __declspec(dllexport) BOOL GetLibraryParagraphMetrics(void* handle, long position,
    float* after, long* rule)
{
    auto& canvas = *static_cast<LibraryCanvas*>(handle);
    ComPtr<ITextRange> range;
    ComPtr<ITextPara> paragraph;
    return SUCCEEDED(canvas.document->Range(position, position, &range)) &&
        SUCCEEDED(range->GetPara(&paragraph)) && SUCCEEDED(paragraph->GetSpaceAfter(after)) &&
        SUCCEEDED(paragraph->GetLineSpacingRule(rule));
}

extern "C" __declspec(dllexport) BOOL GetLibraryRangeText(void* handle, long start, long end, BSTR* text)
{
    auto& canvas = *static_cast<LibraryCanvas*>(handle);
    ComPtr<ITextRange> range;
    ComPtr<ITextRange2> range2;
    return SUCCEEDED(canvas.document->Range(start, end, &range)) &&
        SUCCEEDED(range.As(&range2)) && SUCCEEDED(range2->GetText2(tomNoHidden, text));
}

extern "C" __declspec(dllexport) BOOL GetLibraryRangeFont(void* handle, long position, float* size, long* bold)
{
    auto& canvas = *static_cast<LibraryCanvas*>(handle);
    ComPtr<ITextRange> range;
    ComPtr<ITextFont> font;
    return SUCCEEDED(canvas.document->Range(position, position + 1, &range)) && SUCCEEDED(range->GetFont(&font)) &&
        SUCCEEDED(font->GetSize(size)) && SUCCEEDED(font->GetBold(bold));
}

extern "C" __declspec(dllexport) BOOL HasLibraryEmbeddedObject(void* handle, long position)
{
    auto& canvas = *static_cast<LibraryCanvas*>(handle);
    ComPtr<ITextRange> range;
    ComPtr<IUnknown> object;
    return SUCCEEDED(canvas.document->Range(position, position + 1, &range)) &&
        SUCCEEDED(range->GetEmbeddedObject(&object)) && object != nullptr;
}

extern "C" __declspec(dllexport) BOOL VerifyLibraryImeDraft(void* handle, const wchar_t* text)
{
    auto& canvas = *static_cast<LibraryCanvas*>(handle);
    try
    {
        if (!canvas.BeginIme(false)) return FALSE;
        ComPtr<ITextSelection> selection;
        ComPtr<ITextRange2> range;
        long start = 0, end = 0, count = 0;
        Check(canvas.document->GetSelection(&selection));
        Check(selection.As(&range));
        Check(selection->GetStart(&start));
        Check(selection->GetEnd(&end));
        Check(range->GetCount(&count));
        if (count != 1 || start != canvas.draftRange.cpMin || end != canvas.draftRange.cpMax)
        {
            canvas.RequestFinish(true);
            return FALSE;
        }
        SetTextAt(canvas.document.Get(), canvas.draftRange, text);
        canvas.complete = true;
        canvas.SettleIme();
        return TRUE;
    }
    catch (...) { return FALSE; }
}
#endif

int wmain(int argc, wchar_t* argv[])
{
    const bool interactive = argc == 5 && std::wstring_view(argv[4]) == L"--interactive";
    if (argc != 2 && argc != 4 && !interactive)
    {
        fputs("Usage: NativeRichEditSelectionProbe.exe fixture.rtf [notes_ffi.dll test-store [--interactive]]\n", stderr);
        return 2;
    }
    const auto module = LoadLibraryExW(L"msftedit.dll", nullptr, LOAD_LIBRARY_SEARCH_SYSTEM32);
    if (!module)
        return 2;
    HWND editor = nullptr;
    int exitCode = 0;
    try
    {
        std::ifstream stream(argv[1], std::ios::binary);
        const std::string fixture{std::istreambuf_iterator<char>(stream), {}};
        if (fixture.empty())
            throw std::runtime_error("Read RTF fixture");
        if (argc >= 4)
        {
            winrt::init_apartment(winrt::apartment_type::single_threaded);
            RunRustProbe(fixture, argv[2], argv[3], interactive);
        }
        else
        {
            editor = CreateWindowExW(0, MSFTEDIT_CLASS, L"", ES_MULTILINE,
                0, 0, 640, 480, nullptr, nullptr, GetModuleHandleW(nullptr), nullptr);
            if (!editor)
                throw std::runtime_error("CreateWindowExW");
            LoadFixture(editor, fixture);
            const auto document = OpenDocument(editor);
            const auto before = Find(editor, L"Trước bảng");
            const auto cell = Find(editor, L"A1 Tiếng Việt 😀");
            const auto after = Find(editor, L"Sau bảng");
            const TextSpans spans{before, cell, Find(editor, L"A2"), Find(editor, L"B1"), Find(editor, L"B2"), after};
            CompareSelection(document.Get(), before.cpMin + 2, cell.cpMin + 2);
            CompareSelection(document.Get(), cell.cpMin + 2, before.cpMin + 2);
            CompareSelection(document.Get(), cell.cpMin + 2, after.cpMin + 2);
            CompareSelection(document.Get(), after.cpMin + 2, cell.cpMin + 2);
            ComparePointerSelection(editor, document.Get(), before.cpMin + 2, cell.cpMin + 2);
            ComparePointerSelection(editor, document.Get(), cell.cpMin + 2, before.cpMin + 2);
            CompareLogicalProjection(editor, document.Get(), spans);
            CompareKeyboardProjection(document.Get(), spans);
            CompareDetachedProjection(document.Get(), cell, after);
            CompareSeparatedSelection(editor, document.Get(), before, cell);
            CompareGroupedReplacement(editor, document.Get(), spans);
            CompareEmbeddedDeletion(editor, document.Get());
        }
    }
    catch (const std::exception& error)
    {
        fprintf(stderr, "%s\n", error.what());
        exitCode = 1;
    }
    catch (const winrt::hresult_error& error)
    {
        fprintf(stderr, "%s\n", winrt::to_string(error.message()).c_str());
        exitCode = 1;
    }
    if (editor)
        DestroyWindow(editor);
    FreeLibrary(module);
    return exitCode;
}
