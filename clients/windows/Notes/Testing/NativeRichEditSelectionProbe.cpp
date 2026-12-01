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
#include <cstdio>
#include <fstream>
#include <iterator>
#include <memory>
#include <stdexcept>
#include <string>
#include <type_traits>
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

// This fixture strips row and cell delimiters from the visible selection.
// The application still owns the logical anchor and active endpoint.
using TextSpans = std::array<CHARRANGE, 6>;

static bool ProjectSelection(ITextDocument* document, const TextSpans& spans, long anchor, long active)
{
    ComPtr<ITextSelection> selection;
    ComPtr<ITextRange2> selection2;
    Check(document->GetSelection(&selection));
    Check(selection.As(&selection2));
    ClearSelection(selection.Get(), selection2.Get());
    const auto first = (std::min)(anchor, active);
    const auto last = (std::max)(anchor, active);
    std::array<CHARRANGE, 6> pieces{};
    size_t count = 0;
    for (const auto& span : spans)
    {
        const auto start = (std::max)(first, span.cpMin);
        const auto end = (std::min)(last, span.cpMax);
        if (start < end)
            pieces[count++] = {start, end};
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
        if (index != activeIndex)
            Check(selection2->AddSubrange(pieces[index].cpMin, pieces[index].cpMax, tomFalse));
    }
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
        if (std::none_of(pieces.begin(), pieces.begin() + count, [piece](CHARRANGE expected) {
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
    state.exact = ProjectSelection(state.document, state.spans, state.anchor, state.active);
}

static LRESULT CALLBACK ProjectDrag(HWND editor, UINT message, WPARAM keys, LPARAM position,
    UINT_PTR, DWORD_PTR reference)
{
    auto& state = *reinterpret_cast<PointerProjection*>(reference);
    const bool extend = message == WM_KEYDOWN && state.anchor >= 0 &&
        (keys == VK_LEFT || keys == VK_RIGHT) && GetKeyState(VK_SHIFT) < 0;
    if (!extend && message != WM_LBUTTONDOWN &&
        !(state.dragging && (message == WM_LBUTTONUP || (message == WM_MOUSEMOVE && (keys & MK_LBUTTON)))))
        return DefSubclassProc(editor, message, keys, position);
    try
    {
        if (extend)
        {
            ExtendSelection(state, keys == VK_LEFT ? -1 : 1);
            return 0;
        }
        POINTL point{GET_X_LPARAM(position), GET_Y_LPARAM(position)};
        const auto cp = static_cast<long>(SendMessageW(editor, EM_CHARFROMPOS, 0, reinterpret_cast<LPARAM>(&point)));
        if (message == WM_LBUTTONDOWN)
        {
            state.anchor = cp;
            state.dragging = true;
        }
        if (message == WM_LBUTTONDOWN || cp != state.active)
        {
            state.active = cp;
            state.exact = ProjectSelection(state.document, state.spans, state.anchor, state.active);
        }
        if (message == WM_LBUTTONUP)
            state.dragging = false;
    }
    catch (const std::exception& error)
    {
        state.error = error.what();
        state.dragging = false;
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

static void CompareEmbeddedDeletion(HWND editor, ITextDocument* document)
{
    const auto original = ReadDocument(document);
    const auto picture = original.find(L'\uFFFC');
    const auto link = Find(editor, L"Thẻ liên kết");
    const auto linkInstruction = original.rfind(L"HYPERLINK", static_cast<size_t>(link.cpMin));
    if (picture == std::wstring::npos || linkInstruction == std::wstring::npos)
        throw std::runtime_error("Expected native picture and hyperlink in the fixture");

    ComPtr<ITextSelection> selection;
    ComPtr<ITextRange2> selection2;
    Check(document->GetSelection(&selection));
    Check(selection.As(&selection2));
    const std::array<CHARRANGE, 2> atoms{{
        {static_cast<long>(picture), static_cast<long>(picture + 1)},
        {static_cast<long>(linkInstruction), link.cpMax},
    }};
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
