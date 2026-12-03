using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MemoLex.Core;
using MemoLex.Desktop;

namespace MemoLex;

internal static class MnemonicEditor
{
    internal static IReadOnlyList<string> Types=>MnemonicTypes.All;
    internal static Window Build(Window owner,string word,string noteType,string initial,bool canSync,Func<string,string,bool,Task> save,string? primaryPos=null,Action<string?>? openGuide=null)
    {
        var dialog=InputDialog.Shell(owner,"编辑助记 · "+word,out _);
        dialog.Width=670;dialog.Height=565;dialog.MinWidth=540;dialog.MinHeight=460;dialog.SizeToContent=SizeToContent.Manual;
        var pillStyle=Application.Current.TryFindResource("PillButton") as Style;
        var body=new Grid {Margin=new Thickness(22,16,22,18)};
        foreach(var height in new[]{GridLength.Auto,GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto,GridLength.Auto,GridLength.Auto})body.RowDefinitions.Add(new RowDefinition {Height=height});

        var category=new StackPanel();
        var topCatRow=new DockPanel();
        if(openGuide!=null)
        {
            var guideBtn=new Button {Content="词根词缀速查",FontSize=11,Padding=new Thickness(9,4,9,4),VerticalAlignment=VerticalAlignment.Center,ToolTip="打开零基础词根词缀入门与速查手册"};
            if(pillStyle!=null)guideBtn.Style=pillStyle;
            guideBtn.Click+=(_,_)=>openGuide(null);
            DockPanel.SetDock(guideBtn,Dock.Right);
            topCatRow.Children.Add(guideBtn);
        }
        var type=new ComboBox {ItemsSource=Types,SelectedItem=MnemonicTypes.Normalize(noteType),Width=148,HorizontalAlignment=HorizontalAlignment.Left};
        topCatRow.Children.Add(type);
        var guidance=InputDialog.Text(MnemonicTypes.Description((string)type.SelectedItem));guidance.Margin=new Thickness(0,6,0,0);guidance.FontSize=12;
        category.Children.Add(topCatRow);category.Children.Add(guidance);
        var catBorder=new Border
        {
            Child=category,Padding=new Thickness(13,10,13,10),Margin=new Thickness(0,0,0,10),
            CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1)
        };
        catBorder.SetResourceReference(Border.BackgroundProperty,"CardSoftBrush");
        catBorder.SetResourceReference(Border.BorderBrushProperty,"BorderBrush");
        body.Children.Add(catBorder);
        dialog.RegisterName("MnemonicTypeDescription",guidance);

        var text=new TextBox {Text=initial,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalContentAlignment=VerticalAlignment.Top,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxLength=20000,FontSize=15,FontFamily=new FontFamily("Microsoft YaHei UI")};

        // Helper toolbar for 词根词缀 / 派生 notes
        var helperRow=new WrapPanel {Margin=new Thickness(0,0,0,8),Visibility=Visibility.Collapsed};
        void InsertSnippet(string snippet,int caretOffsetFromEnd=0)
        {
            var start=text.SelectionStart;
            var current=text.Text??"";
            var updated=current.Remove(start,text.SelectionLength).Insert(start,snippet);
            text.Text=updated;
            text.SelectionStart=Math.Clamp(start+snippet.Length-caretOffsetFromEnd,0,updated.Length);
            text.SelectionLength=0;
            text.Focus();
        }
        Button HelperBtn(string label,string tip,Action onClick)
        {
            var b=new Button {Content=label,FontSize=11,Padding=new Thickness(8,3,8,3),Margin=new Thickness(0,0,6,4),ToolTip=tip};
            if(pillStyle!=null)b.Style=pillStyle;
            b.Click+=(_,_)=>onClick();
            return b;
        }
        helperRow.Children.Add(HelperBtn("插入拆解模板","插入「前缀-（意思）＋词根（意思）→整词意思」标准格式",()=>
        {
            var template=$"前缀-（含义）＋{word}（核心义）→整词理解";
            if(string.IsNullOrWhiteSpace(text.Text))text.Text=template;
            else InsertSnippet("\n"+template);
            text.Focus();
        }));
        helperRow.Children.Add(HelperBtn("＋","插入拆解加号",()=>InsertSnippet("＋")));
        helperRow.Children.Add(HelperBtn("（）","插入中文注释括号",()=>InsertSnippet("（）",1)));
        helperRow.Children.Add(HelperBtn("→","插入推导箭头",()=>InsertSnippet("→")));
        var helperTip=InputDialog.Text("按「部件（意思）＋部件（意思）→整词意思」书写，将自动渲染为可点击的词根拆解",status:true);
        helperTip.FontSize=11;helperTip.VerticalAlignment=VerticalAlignment.Center;helperTip.Margin=new Thickness(2,0,0,4);
        helperRow.Children.Add(helperTip);
        Grid.SetRow(helperRow,1);body.Children.Add(helperRow);

        Grid.SetRow(text,2);body.Children.Add(text);dialog.RegisterName("MnemonicText",text);dialog.RegisterName("MnemonicType",type);

        // Live morpheme breakdown preview
        var previewWrap=new WrapPanel();
        var previewCard=new Border
        {
            Margin=new Thickness(0,9,0,0),Padding=new Thickness(10,7,10,7),
            CornerRadius=new CornerRadius(9),BorderThickness=new Thickness(1),
            Child=previewWrap,Visibility=Visibility.Collapsed
        };
        previewCard.SetResourceReference(Border.BackgroundProperty,"CardSoftBrush");
        previewCard.SetResourceReference(Border.BorderBrushProperty,"PillBorderBrush");
        Grid.SetRow(previewCard,3);body.Children.Add(previewCard);

        void RefreshMorphemeHelpers()
        {
            var selectedType=type.SelectedItem as string;
            guidance.Text=MnemonicTypes.Description(selectedType);
            var isMorpheme=MnemonicTypes.Normalize(selectedType) is "词根词缀" or "派生";
            helperRow.Visibility=isMorpheme?Visibility.Visible:Visibility.Collapsed;
            previewWrap.Children.Clear();
            if(!isMorpheme)
            {
                previewCard.Visibility=Visibility.Collapsed;
                return;
            }
            var analysis=MnemonicParts.Analyze(word,selectedType,text.Text??"",wordPrimaryPos:primaryPos);
            if(analysis.Breakdowns.Count==0)
            {
                var emptyPreview=InputDialog.Text("拆解预览：写成「re-（再次）＋view（看）→回头再看」即可实时预览彩色词根拆解",status:true);
                emptyPreview.FontSize=11;
                previewWrap.Children.Add(emptyPreview);
                previewCard.Visibility=Visibility.Visible;
                return;
            }
            var previewLbl=new TextBlock {Text="实时预览：",FontSize=11,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,6,3),Foreground=ThemeManager.Res("AccentDeepBrush","#0A7FB3","#67D2FF")};
            previewWrap.Children.Add(previewLbl);
            var b=analysis.Breakdowns[0];
            for(var i=0;i<b.Parts.Count;i++)
            {
                if(i>0)previewWrap.Children.Add(new TextBlock {Text="＋",FontSize=12,FontWeight=FontWeights.Bold,Foreground=ThemeManager.Hex("#6CA9CC"),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(3,0,3,3)});
                var p=b.Parts[i];
                var chipInner=new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
                chipInner.Children.Add(new TextBlock {Text=p.Form,FontSize=12,FontWeight=FontWeights.Bold,Foreground=ThemeManager.Res("AccentDeepBrush","#0A7FB3","#67D2FF"),VerticalAlignment=VerticalAlignment.Center});
                if(!string.IsNullOrWhiteSpace(p.Role))chipInner.Children.Add(MainWindow.BuildMorphemeRoleBadge(p.Role,9));
                if(!string.IsNullOrWhiteSpace(p.Meaning))
                {
                    var mTb=new TextBlock {Text=" "+p.Meaning,FontSize=10.5,VerticalAlignment=VerticalAlignment.Center};
                    mTb.SetResourceReference(TextBlock.ForegroundProperty,"MutedBrush");
                    chipInner.Children.Add(mTb);
                }
                var pill=new Border {CornerRadius=new CornerRadius(7),BorderThickness=new Thickness(1),Padding=new Thickness(7,2.5,7,2.5),Margin=new Thickness(0,0,0,3),Child=chipInner};
                pill.SetResourceReference(Border.BackgroundProperty,"PillBgBrush");
                pill.SetResourceReference(Border.BorderBrushProperty,"PillBorderBrush");
                previewWrap.Children.Add(pill);
            }
            previewWrap.Children.Add(new TextBlock {Text="→",FontSize=12,FontWeight=FontWeights.Bold,Foreground=ThemeManager.Hex("#6CA9CC"),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5,0,5,3)});
            var expTb=new TextBlock {Text=b.Explanation,FontSize=11.5,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,3)};
            expTb.SetResourceReference(TextBlock.ForegroundProperty,"InkStrongBrush");
            previewWrap.Children.Add(expTb);
            previewCard.Visibility=Visibility.Visible;
        }
        type.SelectionChanged+=(_,_)=>RefreshMorphemeHelpers();
        text.TextChanged+=(_,_)=>RefreshMorphemeHelpers();
        RefreshMorphemeHelpers();

        var status=InputDialog.Text("保存到本地后可离线查看。联网查词时优先显示云端助记；同步到墨墨也会保留本地副本。", status: true);status.Margin=new Thickness(0,10,0,11);Grid.SetRow(status,4);body.Children.Add(status);
        var buttons=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};Grid.SetRow(buttons,5);body.Children.Add(buttons);
        var cancel=new Button {Content="取消",Margin=new Thickness(0,0,8,0)};cancel.Click+=(_,_)=>dialog.Close();buttons.Children.Add(cancel);
        var local=new Button {Content="保存到本地",Margin=new Thickness(0,0,8,0),IsDefault=true,Style=(Style)Application.Current.FindResource("PillButton")};buttons.Children.Add(local);dialog.RegisterName("SaveMnemonicLocal",local);
        var cloud=new Button {Content="同步到墨墨",Style=(Style)Application.Current.FindResource("AccentButton"),Visibility=canSync?Visibility.Visible:Visibility.Collapsed};buttons.Children.Add(cloud);dialog.RegisterName("SaveMnemonicCloud",cloud);
        InputDialog.SetBody(dialog,body);var busy=false;
        dialog.Closing+=(_,e)=>{if(busy)e.Cancel=true;};
        async Task Save(bool sync)
        {
            if(string.IsNullOrWhiteSpace(text.Text)){status.Text="请先填写助记内容。";return;}
            if(type.SelectedItem is not string selectedType||!MnemonicTypes.IsAllowed(selectedType)){status.Text="请选择助记类型。";return;}
            busy=true;body.IsEnabled=false;status.Text=sync?"正在保存并同步到墨墨…":"正在保存本地助记…";
            try{await save(selectedType,text.Text.Trim(),sync);busy=false;dialog.Close();}
            catch(Exception error){status.Text=error is Services.MaiMemoException or ArgumentException or System.IO.IOException?error.Message:"未能保存助记，请稍后重试。";}
            finally{busy=false;body.IsEnabled=true;}
        }
        local.Click+=async(_,_)=>await Save(false);cloud.Click+=async(_,_)=>await Save(true);
        return dialog;
    }
}
