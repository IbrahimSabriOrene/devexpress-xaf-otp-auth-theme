using DevExpress.ExpressApp.Blazor.Components.Models;
using DevExpress.ExpressApp.Blazor.Templates;
using DevExpress.ExpressApp.Blazor.Templates.Toolbar.ActionControls;
using DevExpress.ExpressApp.SystemModule;
using DevExpress.ExpressApp.Templates;
using DevExpress.ExpressApp.Templates.ActionControls;
using Microsoft.AspNetCore.Components;

namespace DevexpressXAFBlazorOtp.Blazor.Server.Templates;

public class CustomLogonTemplate : WindowTemplateBase, ITemplateToolbarProvider, ILogonFormTemplate {
    public CustomLogonTemplate() {
        Toolbar = new DxToolbarAdapter(new DxToolbarModel {
            AdaptivityAutoHideRootItems = false,
            AdaptivityAutoCollapseItemsToIcons = false
        });
        Toolbar.AddActionContainer(DialogController.DialogActionContainerName);

        AdditionalToolbar = new DxToolbarAdapter(new DxToolbarModel());
        AdditionalToolbar.ImageSize = 16;
        AdditionalToolbar.ToolbarModel.CssClass = "custom-logon-additional-toolbar";
        AdditionalToolbar.AddActionContainer("AdditionalLogonActions");
    }

    public DxToolbarAdapter Toolbar { get; }
    public DxToolbarAdapter AdditionalToolbar { get; }
    public string HeaderCaption { get; set; }
    public bool NeedLogonParameters { get; set; }
    public int ExternalAuthenticationSchemeCount { get; set; }

    protected override IEnumerable<IActionControlContainer> GetActionControlContainers() =>
        Toolbar.ActionContainers.Concat(AdditionalToolbar.ActionContainers);

    protected override RenderFragment CreateComponent() => CustomLogonTemplateComponent.Create(this);

}
