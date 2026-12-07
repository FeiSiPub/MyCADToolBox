using System;
using System.Drawing;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.Windows;
using Acad = Autodesk.AutoCAD.ApplicationServices.Core.Application;

[assembly: ExtensionApplication(typeof(MyCADToolBox.AutoCAD.Plugin))]
[assembly: CommandClass(typeof(MyCADToolBox.AutoCAD.Plugin))]

namespace MyCADToolBox.AutoCAD
{
    public sealed class Plugin : IExtensionApplication
    {
        private static PaletteSet palette;
        private static ToolboxPanel panel;
        internal static DrawingCommands Runtime { get; private set; }

        public void Initialize()
        {
            Runtime = new DrawingCommands();
        }

        [CommandMethod("MYCADTOOLBOX", CommandFlags.Session)]
        public static void Open()
        {
            if (palette == null)
            {
                panel = new ToolboxPanel(Runtime);
                palette = new PaletteSet("我的工具箱", new Guid("ef74acc6-ac67-487b-b930-a6703f810c94"))
                {
                    Style = PaletteSetStyles.ShowCloseButton | PaletteSetStyles.ShowAutoHideButton |
                        PaletteSetStyles.ShowPropertiesMenu,
                    MinimumSize = new Size(180, 210), Size = new Size(260, 430), KeepFocus = false
                };
                palette.Add("命令", panel);
                Acad.Idle += RefreshPanel;
            }
            palette.Visible = true;
        }

        private static void RefreshPanel(object sender, EventArgs e)
        {
            if (palette?.Visible != true) return;
            panel.RefreshIfChanged();
        }

        public void Terminate()
        {
            Acad.Idle -= RefreshPanel;
            Runtime?.Dispose();
            panel?.Dispose();
            palette?.Dispose();
        }
    }
}
