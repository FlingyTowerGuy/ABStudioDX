using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ABStudio.Misc
{
    public enum ThemeMode
    {
        Light,
        Dark
    }

    /// <summary>
    /// Holds the application palette and applies it to forms, controls and menus.
    /// Use <see cref="Apply(Form)"/> once a form is built, then <see cref="Toggle"/> to switch mode.
    /// </summary>
    public static class Theme
    {
        private const int DwmUseImmersiveDarkMode = 20;
        private const int DwmUseImmersiveDarkModeLegacy = 19;

        private static readonly string SettingsFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AB Studio");
        private static readonly string SettingsFile = Path.Combine(SettingsFolder, "settings.ini");

        private static readonly List<Form> openForms = new List<Form>();
        private static readonly Font checkFont = new Font("Segoe UI", 8F, FontStyle.Bold);

        static Theme()
        {
            Mode = SystemPrefersDark() ? ThemeMode.Dark : ThemeMode.Light;
            Load();
        }

        public static ThemeMode Mode { get; private set; }
        public static bool IsDark { get { return Mode == ThemeMode.Dark; } }

        public static Color WindowBack { get; private set; }
        public static Color Surface { get; private set; }
        public static Color SurfaceAlt { get; private set; }
        public static Color Canvas { get; private set; }
        public static Color InputBack { get; private set; }
        public static Color Border { get; private set; }
        public static Color Text { get; private set; }
        public static Color TextMuted { get; private set; }
        public static Color Accent { get; private set; }
        public static Color Hover { get; private set; }

        /// <summary>Color of the selected sprite rectangle.</summary>
        public static Color Selection { get; private set; }

        /// <summary>Color of the unselected sprite rectangles.</summary>
        public static Color Rect { get; private set; }

        public static event EventHandler Changed;

        public static void Toggle()
        {
            Mode = IsDark ? ThemeMode.Light : ThemeMode.Dark;
            Save();
            ApplyPalette();
            ReapplyOpenForms();

            EventHandler handler = Changed;
            if (handler != null)
                handler(null, EventArgs.Empty);
        }

        public static void Apply(Form form)
        {
            if (form == null)
                return;

            if (!openForms.Contains(form))
            {
                openForms.Add(form);
                form.FormClosed += OpenForm_FormClosed;
            }

            ApplyToForm(form);
        }

        private static void OpenForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            Form form = sender as Form;
            if (form != null)
            {
                form.FormClosed -= OpenForm_FormClosed;
                openForms.Remove(form);
            }
        }

        private static void ReapplyOpenForms()
        {
            foreach (Form form in openForms.ToArray())
            {
                if (form == null || form.IsDisposed)
                {
                    openForms.Remove(form);
                    continue;
                }

                ApplyToForm(form);
            }
        }

        private static void ApplyToForm(Form form)
        {
            form.BackColor = WindowBack;
            form.ForeColor = Text;

            foreach (Control control in form.Controls)
                ApplyTree(control, form);

            if (form.MainMenuStrip != null)
                StyleMenuStrip(form.MainMenuStrip);

            ApplyTitleBar(form);
            form.Invalidate(true);
        }

        private static void ApplyTree(Control control, Control parent)
        {
            Color parentBack = (parent == null) ? WindowBack : parent.BackColor;
            ApplyToControl(control, parentBack);

            foreach (Control child in control.Controls)
                ApplyTree(child, control);
        }

        private static void ApplyToControl(Control control, Color parentBack)
        {
            try
            {
                if (control is MenuStrip)
                {
                    StyleMenuStrip((MenuStrip)control);
                    return;
                }

                if (control is ToolStrip)
                {
                    ToolStrip strip = (ToolStrip)control;
                    strip.BackColor = Surface;
                    strip.ForeColor = Text;
                    strip.Renderer = new ModernRenderer();
                    return;
                }

                if (control is Button)
                {
                    StyleButton((Button)control);
                    return;
                }

                if (control is TextBox)
                {
                    TextBox textBox = (TextBox)control;
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                    textBox.BackColor = InputBack;
                    textBox.ForeColor = Text;
                    return;
                }

                if (control is ComboBox)
                {
                    StyleComboBox((ComboBox)control);
                    return;
                }

                if (control is NumericUpDown)
                {
                    NumericUpDown upDown = (NumericUpDown)control;
                    upDown.BorderStyle = BorderStyle.FixedSingle;
                    upDown.BackColor = InputBack;
                    upDown.ForeColor = Text;
                    return;
                }

                if (control is GroupBox)
                {
                    GroupBox box = (GroupBox)control;
                    box.FlatStyle = FlatStyle.Flat;
                    box.BackColor = parentBack;
                    box.ForeColor = TextMuted;
                    return;
                }

                if (control is PictureBox)
                {
                    control.BackColor = Canvas;
                    return;
                }

                if (control is Panel)
                {
                    control.BackColor = IsCanvasName(control.Name) ? Canvas : parentBack;
                    return;
                }

                if (control is Label)
                {
                    control.BackColor = parentBack;
                    control.ForeColor = Text;
                    return;
                }

                control.BackColor = parentBack;
                control.ForeColor = Text;
            }
            catch (Exception)
            {
                // A control that refuses the palette keeps its default look.
            }
        }

        private static bool IsCanvasName(string name)
        {
            return name == "imageViewPanel" || name == "insideViewPanel";
        }

        private static void StyleButton(Button button)
        {
            button.UseVisualStyleBackColor = false;
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = SurfaceAlt;
            button.ForeColor = Text;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.MouseOverBackColor = Hover;
            button.FlatAppearance.MouseDownBackColor = Hover;
            button.Cursor = Cursors.Hand;
        }

        private static void StyleComboBox(ComboBox combo)
        {
            combo.FlatStyle = FlatStyle.Flat;
            combo.BackColor = Surface;
            combo.ForeColor = Text;

            if (combo.DrawMode != DrawMode.OwnerDrawFixed)
            {
                combo.DrawMode = DrawMode.OwnerDrawFixed;
                combo.ItemHeight = combo.Font.Height + 4;
            }

            combo.DrawItem -= ComboDrawItem;
            combo.DrawItem += ComboDrawItem;
        }

        private static void ComboDrawItem(object sender, DrawItemEventArgs e)
        {
            ComboBox combo = sender as ComboBox;
            if (combo == null)
                return;

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color back = selected ? Hover : Surface;

            using (SolidBrush brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);

            if (e.Index >= 0 && e.Index < combo.Items.Count)
            {
                TextRenderer.DrawText(
                    e.Graphics,
                    combo.Items[e.Index].ToString(),
                    combo.Font,
                    e.Bounds,
                    Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private static void StyleMenuStrip(MenuStrip strip)
        {
            strip.BackColor = Surface;
            strip.ForeColor = Text;
            strip.GripStyle = ToolStripGripStyle.Hidden;
            strip.Renderer = new ModernRenderer();

            foreach (ToolStripItem item in strip.Items)
                StyleMenuItem(item);
        }

        private static void StyleMenuItem(ToolStripItem item)
        {
            item.ForeColor = Text;

            ToolStripMenuItem menuItem = item as ToolStripMenuItem;
            if (menuItem != null)
            {
                foreach (ToolStripItem child in menuItem.DropDownItems)
                    StyleMenuItem(child);
            }
        }

        /*************/
        /* Title bar */
        /*************/

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private static void ApplyTitleBar(Form form)
        {
            if (form == null || form.IsDisposed)
                return;

            if (!form.IsHandleCreated)
            {
                form.HandleCreated += Form_HandleCreated;
                return;
            }

            try
            {
                int useDark = IsDark ? 1 : 0;

                if (DwmSetWindowAttribute(form.Handle, DwmUseImmersiveDarkMode, ref useDark, sizeof(int)) != 0)
                    DwmSetWindowAttribute(form.Handle, DwmUseImmersiveDarkModeLegacy, ref useDark, sizeof(int));
            }
            catch (Exception)
            {
                // Older Windows versions and other systems keep the normal title bar.
            }
        }

        private static void Form_HandleCreated(object sender, EventArgs e)
        {
            Form form = sender as Form;
            if (form == null)
                return;

            form.HandleCreated -= Form_HandleCreated;
            ApplyTitleBar(form);
        }

        /**************/
        /* Palette    */
        /**************/

        private static void ApplyPalette()
        {
            if (IsDark)
            {
                WindowBack = Color.FromArgb(27, 29, 33);
                Surface = Color.FromArgb(36, 39, 44);
                SurfaceAlt = Color.FromArgb(45, 49, 56);
                Canvas = Color.FromArgb(16, 18, 21);
                InputBack = Color.FromArgb(42, 46, 52);
                Border = Color.FromArgb(58, 63, 71);
                Text = Color.FromArgb(230, 232, 235);
                TextMuted = Color.FromArgb(155, 163, 174);
                Accent = Color.FromArgb(255, 107, 94);
                Hover = Color.FromArgb(52, 58, 66);
                Selection = Color.FromArgb(255, 107, 94);
                Rect = Color.FromArgb(76, 195, 138);
            }
            else
            {
                WindowBack = Color.FromArgb(243, 244, 246);
                Surface = Color.FromArgb(255, 255, 255);
                SurfaceAlt = Color.FromArgb(255, 255, 255);
                Canvas = Color.FromArgb(223, 227, 232);
                InputBack = Color.FromArgb(255, 255, 255);
                Border = Color.FromArgb(201, 206, 214);
                Text = Color.FromArgb(31, 35, 40);
                TextMuted = Color.FromArgb(107, 114, 128);
                Accent = Color.FromArgb(224, 48, 30);
                Hover = Color.FromArgb(237, 239, 242);
                Selection = Color.FromArgb(224, 48, 30);
                Rect = Color.FromArgb(47, 158, 68);
            }
        }

        /**************/
        /* Settings   */
        /**************/

        private static void Load()
        {
            try
            {
                if (File.Exists(SettingsFile))
                {
                    foreach (string line in File.ReadAllLines(SettingsFile))
                    {
                        string[] parts = line.Split('=');
                        if (parts.Length != 2)
                            continue;

                        if (parts[0].Trim() == "theme")
                            Mode = (parts[1].Trim() == "dark") ? ThemeMode.Dark : ThemeMode.Light;
                    }
                }
            }
            catch (Exception)
            {
                // Unreadable settings keep the detected mode.
            }

            ApplyPalette();
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(SettingsFolder);
                File.WriteAllText(SettingsFile, "theme=" + (IsDark ? "dark" : "light") + Environment.NewLine);
            }
            catch (Exception)
            {
                // A read-only profile still keeps the mode for this session.
            }
        }

        private static bool SystemPrefersDark()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key == null)
                        return false;

                    object value = key.GetValue("AppsUseLightTheme");
                    if (value is int)
                        return (int)value == 0;
                }
            }
            catch (Exception)
            {
                // Not on Windows: keep the light theme.
            }

            return false;
        }

        /***************/
        /* Menu look   */
        /***************/

        private sealed class ModernColorTable : ProfessionalColorTable
        {
            public override Color MenuStripGradientBegin { get { return Theme.Surface; } }
            public override Color MenuStripGradientEnd { get { return Theme.Surface; } }
            public override Color MenuItemSelected { get { return Theme.Hover; } }
            public override Color MenuItemSelectedGradientBegin { get { return Theme.Hover; } }
            public override Color MenuItemSelectedGradientEnd { get { return Theme.Hover; } }
            public override Color MenuItemPressedGradientBegin { get { return Theme.SurfaceAlt; } }
            public override Color MenuItemPressedGradientEnd { get { return Theme.SurfaceAlt; } }
            public override Color MenuItemBorder { get { return Theme.Border; } }
            public override Color MenuBorder { get { return Theme.Border; } }
            public override Color ToolStripDropDownBackground { get { return Theme.Surface; } }
            public override Color ImageMarginGradientBegin { get { return Theme.Surface; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.Surface; } }
            public override Color ImageMarginGradientEnd { get { return Theme.Surface; } }
            public override Color SeparatorDark { get { return Theme.Border; } }
            public override Color SeparatorLight { get { return Theme.Surface; } }
            public override Color CheckBackground { get { return Theme.Hover; } }
            public override Color CheckSelectedBackground { get { return Theme.Accent; } }
            public override Color CheckPressedBackground { get { return Theme.Accent; } }
            public override Color ToolStripBorder { get { return Theme.Border; } }
            public override Color ToolStripGradientBegin { get { return Theme.Surface; } }
            public override Color ToolStripGradientMiddle { get { return Theme.Surface; } }
            public override Color ToolStripGradientEnd { get { return Theme.Surface; } }
            public override Color ButtonSelectedHighlight { get { return Theme.Hover; } }
            public override Color ButtonSelectedHighlightBorder { get { return Theme.Border; } }
            public override Color ButtonPressedHighlight { get { return Theme.SurfaceAlt; } }
            public override Color ButtonCheckedHighlight { get { return Theme.Hover; } }
            public override Color ToolStripPanelGradientBegin { get { return Theme.Surface; } }
            public override Color ToolStripPanelGradientEnd { get { return Theme.Surface; } }
            public override Color OverflowButtonGradientBegin { get { return Theme.Surface; } }
            public override Color OverflowButtonGradientMiddle { get { return Theme.Surface; } }
            public override Color OverflowButtonGradientEnd { get { return Theme.Surface; } }
        }

        private sealed class ModernRenderer : ToolStripProfessionalRenderer
        {
            public ModernRenderer() : base(new ModernColorTable())
            {
                RoundedEdges = false;
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? Theme.Text : Theme.TextMuted;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = e.Item.Enabled ? Theme.Text : Theme.TextMuted;
                base.OnRenderArrow(e);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                Rectangle bounds = e.ImageRectangle;
                if (bounds.Width <= 0 || bounds.Height <= 0)
                    bounds = new Rectangle(0, 0, e.Item.Height, e.Item.Height);

                using (SolidBrush brush = new SolidBrush(Theme.Accent))
                    e.Graphics.FillRectangle(brush, bounds);

                TextRenderer.DrawText(
                    e.Graphics,
                    "\u2713",
                    checkFont,
                    bounds,
                    Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }
}
