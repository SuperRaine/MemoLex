using System.Runtime.InteropServices;
using System.Windows;
using MemoLex.Core;
using MemoLex.Services;

namespace MemoLex;
public partial class MainWindow
{
    private DoubleCopyMonitor? _doubleCopy;
    private CancellationTokenSource? _clipboardCts;
    private void RefreshDoubleCopy()
    {
        _doubleCopy?.Dispose();_doubleCopy=null;
        _clipboardCts?.Cancel();
        if(!_desktopIntegration||!_preferences.DoubleCopyEnabled||IsMandatoryUpdateLocked)return;
        // The hook calls back on its own thread; the work happens on the UI thread, queued behind whatever it is doing.
        try{_doubleCopy=new DoubleCopyMonitor(signal=>Dispatcher.BeginInvoke(new Action(()=>DoubleCopyAsync(signal))));}
        catch{StatusText.Text="连按两次 Ctrl+C 暂时不可用，请使用剪贴板查词快捷键。";}
    }
    private async void DoubleCopyAsync(DoubleCopySignal signal)
    {
        if(IsMandatoryUpdateLocked||_editingSettings||_screenTranslating||!_ready||OwnedWindows.Cast<Window>().Any(window=>window.IsVisible))return;
        DoubleCopyMonitor.GetWindowThreadProcessId(signal.Foreground,out var process);
        if(process==Environment.ProcessId)return;
        _clipboardCts?.Cancel();_clipboardCts?.Dispose();_clipboardCts=new();var cancellation=_clipboardCts.Token;
        try
        {
            // Let the source application handle both normal copy events first, and finish writing a large selection.
            var settle=new ClipboardSettle(signal.InitialSequence);
            for(var attempt=0;attempt<40;attempt++)
            {
                await Task.Delay(40,cancellation);
                if(DoubleCopyMonitor.GetForegroundWindow()!=signal.Foreground)return;
                if(!settle.Ready(DoubleCopyMonitor.GetClipboardSequenceNumber()))continue;
                string text;
                try
                {
                    if(!Clipboard.ContainsText())continue;
                    text=Clipboard.GetText();
                }
                catch(ExternalException){continue;}
                if(ClipboardLookup.Classify(text,word=>_dictionary.Lookup(word)!=null).Kind==ClipboardLookupKind.Ignore)return;
                RestoreWindow();
                await ProcessClipboardTextAsync(text);
                return;
            }
        }
        catch(OperationCanceledException){ }
        catch(Exception)
        {
            StatusText.Text="这段复制的文字没能处理，请重试或使用剪贴板查词快捷键。";
        }
    }
    internal async Task ProcessClipboardTextAsync(string text)
    {
        if(!_ready)return;
        var request=ClipboardLookup.Classify(text,word=>_dictionary.Lookup(word)!=null);
        switch(request.Kind)
        {
            case ClipboardLookupKind.Word:await LoadWordAsync(request.Text);break;
            case ClipboardLookupKind.Chinese:
                await SearchChineseAsync(request.Text);
                if(_viewTarget==ViewTarget.ChineseSearch&&_chineseQuery==request.Text&&_chineseReady&&_chineseTotal==0)await TranslateClipboardAsync(request.Text,"zh-CN|en");
                break;
            case ClipboardLookupKind.Paragraph:await TranslateClipboardAsync(request.Text,request.Direction);break;
            default:StatusText.Text="剪贴板中没有可查询的文字。";break;
        }
    }
    private async Task TranslateClipboardAsync(string text,string direction,string sourceLabel="段落翻译")
    {
        // Text that arrives from the clipboard or a screenshot does not need typing: keep the keyboard focus out of the
        // input box, so the input method does not attach to a box holding thousands of characters.
        CancelTranslation();_lastTranslationSourceLabel=sourceLabel;OpenTranslationView(focusInput:false);
        TranslationInput.Text=text;TranslationDirectionCombo.SelectedIndex=direction=="zh-CN|en"?1:0;
        await TranslateParagraphAsync();
    }
}
