using System.Windows;
using System.Windows.Input;

namespace MemoLex;

public partial class MainWindow
{
    private SpotlightTourController? _onboardingTour;
    internal bool IsOnboardingOpen => _onboardingTour?.IsActive == true;

    internal void StartOnboarding()
    {
        if (IsMandatoryUpdateLocked || IsOnboardingOpen || !_ready || _adding || _refreshing) return;

        if (_viewTarget != ViewTarget.Word)
        {
            CancelChineseSearch();
            CancelTranslation();
            _viewTarget = ViewTarget.Word;
            ResultScroll.Visibility = Visibility.Visible;
            TranslationView.Visibility = Visibility.Collapsed;
            ChineseSearchView.Visibility = Visibility.Collapsed;
        }

        var originalOffset = ResultScroll.VerticalOffset;
        var steps = new OnboardingStep[]
        {
            new("查单词，再试试能否想起它",
                "在搜索框输入 export 查释义，也可以输入「出口」反查英文。打开「先回想」后，再查同一个词时会先遮住释义，想好后按空格揭晓。",
                () => [SearchHeadingRow, SearchBox], SpotlightPlacement.Right),
            new("拆开 export，记住一组词",
                "在词条的「我的助记」里点「词根入门」。port 表示「搬运」。加上向外的 ex-，export 就是「出口」。换成向内的 im-，import 就是「进口」。",
                () => [RootAffixGuideButton], SpotlightPlacement.Left, Prepare: () =>
                {
                    if (_recallModeActive) StopRecallMode();
                }),
            new("把读过的句子变成填空题",
                "用「段落翻译」或「截图翻译」读文章。右键点击重点生词，选「收藏所在例句」。在「我的例句」点「开始自测」，从四个选项里填回原词。",
                () => [MySentencesButton], SpotlightPlacement.Right),
            new("把生词带到墨墨里复习",
                "登录墨墨后，在这里选好云词本，再到词条页点「加入云词本」。想今天就学，点「今日新学」，随后可在「今日学习」查看。",
                () => [CloudNotepadCard], SpotlightPlacement.Right)
        };

        _onboardingTour = new SpotlightTourController(
            OnboardingHost,
            steps,
            onFinished: () =>
            {
                _onboardingTour = null;
                ResultScroll.ScrollToVerticalOffset(originalOffset);
                _preferences.OnboardingCompleted = true;
                _preferences.Save();
                QueuePendingUpdateNotice();
            });

        _onboardingTour.Start();
    }

    private bool HandleOnboardingKey(Key key) => _onboardingTour?.HandleKey(key) == true;

    private void StopOnboardingOnExit()
    {
        if (_onboardingTour != null)
        {
            _preferences.OnboardingCompleted = true;
            _onboardingTour.Stop();
            _onboardingTour = null;
        }
    }
}
