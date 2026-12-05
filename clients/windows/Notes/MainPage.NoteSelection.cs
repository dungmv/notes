using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;

namespace Notes;

public sealed partial class MainPage
{
    private RichEditBox? noteSelectionOwner;

    private IEnumerable<RichEditBox> NoteTextControls() =>
        canvasList.Select(canvas => canvas.Box)
            .Concat(views.Values.SelectMany(view => view.Fields.Select(field => field.Control)));

    private void RegisterNoteSelection(RichEditBox box)
    {
        AddSelectionShortcut(box, VirtualKey.A, () => views.Count > 0, () => SelectNote(box));
        AddSelectionShortcut(box, VirtualKey.C, () => noteSelectionOwner == box, CopyNoteSelection);
        AddSelectionShortcut(box, VirtualKey.X, () => noteSelectionOwner == box, CutNoteSelection);

        box.CopyingToClipboard += (_, args) =>
        {
            if (noteSelectionOwner != box) return;
            args.Handled = true;
            Run(CopyNoteSelection);
        };
        box.CuttingToClipboard += (_, args) =>
        {
            if (noteSelectionOwner != box) return;
            args.Handled = true;
            Run(CutNoteSelection);
        };
        box.Paste += async (_, args) =>
        {
            if (noteSelectionOwner != box) return;
            args.Handled = true;
            if (ReadOnlyNote) return;
            try
            {
                var clipboard = Clipboard.GetContent();
                if (!clipboard.Contains(StandardDataFormats.Text)) return;
                var text = await clipboard.GetTextAsync();
                if (noteSelectionOwner == box)
                    ReplaceNoteSelection(text.Replace("\r\n", "\r").Replace('\n', '\r'));
            }
            catch (Exception error) { Report(error.Message); }
        };
        box.GotFocus += (_, _) =>
        {
            if (noteSelectionOwner != box) ClearNoteSelection();
        };
    }

    private void AddSelectionShortcut(RichEditBox box, VirtualKey key, Func<bool> applies, Action action)
    {
        var shortcut = new KeyboardAccelerator
        {
            Key = key, Modifiers = VirtualKeyModifiers.Control, ScopeOwner = box,
        };
        shortcut.Invoked += (_, args) =>
        {
            if (!applies() || IsComposing) return;
            ResetAutoLock();
            args.Handled = true;
            Run(action);
        };
        box.KeyboardAccelerators.Add(shortcut);
    }

    private bool HandleNoteSelectionKeys(KeyRoutedEventArgs args)
    {
        if (active?.Control is not { FocusState: not FocusState.Unfocused } box || IsComposing) return false;
        var control = IsDown(VirtualKey.Control);
        if (noteSelectionOwner != box) return false;
        var shift = IsDown(VirtualKey.Shift);
        if (args.Key is VirtualKey.Back or VirtualKey.Delete) Run(() => ReplaceNoteSelection(""));
        else if (args.Key == VirtualKey.Enter && !control)
            Run(() => ReplaceNoteSelection(shift ? "\v" : "\r"));
        else if (args.Key == VirtualKey.Escape) ClearNoteSelection();
        else
        {
            if (args.Key is VirtualKey.Left or VirtualKey.Right or VirtualKey.Up or VirtualKey.Down
                or VirtualKey.Home or VirtualKey.End or VirtualKey.PageUp or VirtualKey.PageDown or VirtualKey.Tab
                || control && args.Key is VirtualKey.B or VirtualKey.F or VirtualKey.I or VirtualKey.K
                    or VirtualKey.L or VirtualKey.U or VirtualKey.Y or VirtualKey.Z)
                ClearNoteSelection();
            return false;
        }
        args.Handled = true;
        return true;
    }

    private void SelectNote(RichEditBox owner)
    {
        noteSelectionOwner = owner;
        var brush = owner.SelectionHighlightColor;
        foreach (var box in NoteTextControls())
        {
            box.SelectionHighlightColorWhenNotFocused = brush;
            box.Document.Selection.SetRange(0, ReadTom(box).Length);
        }
        foreach (var view in views.Values)
        {
            view.SelectionOutline.BorderBrush = brush;
            view.SelectionOutline.Visibility = Visibility.Visible;
        }
    }

    private void ClearNoteSelection()
    {
        if (noteSelectionOwner is null) return;
        noteSelectionOwner = null;
        foreach (var box in NoteTextControls())
        {
            var selection = box.Document.Selection;
            selection.SetRange(selection.StartPosition, selection.StartPosition);
            box.ClearValue(RichEditBox.SelectionHighlightColorWhenNotFocusedProperty);
        }
        foreach (var view in views.Values) view.SelectionOutline.Visibility = Visibility.Collapsed;
    }

    private string NoteSelectionText() => string.Join("\r\n", blockOrder.Select(id =>
    {
        var block = blockData[id];
        if (block.Rows is { } rows)
            return string.Join("\r\n", rows.Select(row => string.Join('\t', row.Select(cell => cell.Text))));
        return block.Content?.Text ?? block.Label ?? (block.Kind == "image" ? "[Ảnh]" : "");
    }));

    private void CopyNoteSelection()
    {
        var data = new DataPackage();
        data.SetText(NoteSelectionText());
        Clipboard.SetContent(data);
    }

    private void CutNoteSelection()
    {
        if (ReadOnlyNote) return;
        CopyNoteSelection();
        ReplaceNoteSelection("");
    }

    private bool SubmitNoteReplacement(RichEditBox box, string text)
    {
        if (noteSelectionOwner != box) return false;
        ReplaceNoteSelection(text);
        return true;
    }

    private void ReplaceNoteSelection(string text)
    {
        if (ReadOnlyNote) return;
        var textBlocks = blockOrder.Select(id => blockData[id]).Where(block => block.Content is not null).ToArray();
        var operations = new List<object>();
        // Keep one block so the editor always has a paragraph to place the caret in.
        var anchor = textBlocks.FirstOrDefault() ?? blockData[blockOrder[0]];
        foreach (var id in blockOrder.AsEnumerable().Reverse())
            if (blockData[id].Content is null)
                operations.Add(new { type = "remove_embed", id });

        foreach (var block in textBlocks)
        {
            if (block.Content!.Text.Length > 0)
                operations.Add(Replace(FieldFor(block.Id)!, 0, block.Content.Text.Length, ""));
        }
        foreach (var block in textBlocks.Skip(1).Reverse())
            operations.Add(new { type = "merge_previous", id = block.Id });
        if (anchor.Kind is "checklist" or "styled")
            operations.Add(new { type = "paragraph_style", id = anchor.Id, style = (string?)null, checklist = false });

        var targetId = anchor.Id;
        var paragraphs = text.Split('\r');
        for (var index = 0; index < paragraphs.Length; index++)
        {
            if (index > 0)
            {
                var nextId = Guid.NewGuid().ToString("N");
                operations.Add(new { type = "split_paragraph", id = targetId,
                    offset = paragraphs[index - 1].Length, new_id = nextId });
                targetId = nextId;
            }
            // Paragraph boundaries from RichEdit are structural. A soft break stays in the block.
            var paragraph = paragraphs[index];
            if (paragraph.Length > 0)
                operations.Add(new { type = "replace", id = targetId, cell = (Cell?)null,
                    start = 0, end = 0, text = paragraph.Replace('\v', '\n') });
        }

        ClearNoteSelection();
        ApplyBatch([.. operations]);
        if (FieldFor(targetId) is { } field) RestoreSelection(field, paragraphs[^1].Length, paragraphs[^1].Length);
    }
}
