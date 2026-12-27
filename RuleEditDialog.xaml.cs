using System.Windows;
using FocusGuard.Models;

namespace FocusGuard;

public partial class RuleEditDialog : Window
{
    public BlockRule ResultRule { get; private set; }
    public bool IsDeleted { get; private set; }

    private readonly bool _isEditing;

    public RuleEditDialog(BlockRule? existing = null, bool allowDelete = false)
    {
        InitializeComponent();
        if (existing is not null)
        {
            _isEditing = allowDelete;
            DialogTitle.Text = allowDelete ? "编辑拦截规则" : "添加拦截规则";
            ResultRule = existing.Clone();
            NameBox.Text = existing.Name;
            KeywordsBox.Text = existing.Keywords;
            ProcessBox.Text = existing.ProcessNames;
            if (allowDelete)
                DeleteButton.Visibility = Visibility.Visible;
        }
        else
        {
            DialogTitle.Text = "添加拦截规则";
            ResultRule = new BlockRule();
        }
        Loaded += (_, _) => NameBox.Focus();
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        var keywords = KeywordsBox.Text.Trim();
        var procs = ProcessBox.Text.Trim();

        if (string.IsNullOrEmpty(name))
        {
            System.Windows.MessageBox.Show(this, "请填写规则名称。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            NameBox.Focus();
            return;
        }

        if (string.IsNullOrEmpty(keywords) && string.IsNullOrEmpty(procs))
        {
            System.Windows.MessageBox.Show(this, "请至少填写一个窗口标题关键词或进程名。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            KeywordsBox.Focus();
            return;
        }

        ResultRule.Name = name;
        ResultRule.Keywords = keywords;
        ResultRule.ProcessNames = procs;
        DialogResult = true;
    }

    private void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (!_isEditing) return;
        var res = System.Windows.MessageBox.Show(
            this,
            $"确定要删除规则「{ResultRule.Name}」吗？",
            "删除规则",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (res == MessageBoxResult.Yes)
        {
            IsDeleted = true;
            DialogResult = true;
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
