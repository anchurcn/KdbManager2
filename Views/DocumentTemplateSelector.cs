using System.Windows;
using System.Windows.Controls;
using KdbManager2.ViewModels;

namespace KdbManager2.Views;

/// <summary>
/// AvalonDock文档模板选择器
/// </summary>
public class DocumentTemplateSelector : DataTemplateSelector
{
    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is QueryDocumentViewModel && container is FrameworkElement element)
        {
            // 为查询文档创建模板
            return CreateQueryDocumentTemplate(element);
        }

        return base.SelectTemplate(item, container);
    }

    private DataTemplate CreateQueryDocumentTemplate(FrameworkElement element)
    {
        var template = new DataTemplate(typeof(QueryDocumentViewModel));
        
        // 创建QueryDocumentView作为模板内容
        var factory = new FrameworkElementFactory(typeof(QueryDocumentView));
        template.VisualTree = factory;
        
        return template;
    }
}
