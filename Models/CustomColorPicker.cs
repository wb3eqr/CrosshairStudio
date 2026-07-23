using System.Runtime.InteropServices;
using System.Windows.Media;

namespace CrosshairStudio.Models;

public class CustomColorPicker
{
    private const int CC_RGBINIT = 0x1;
    private const int CC_FULLOPEN = 0x2;
    private const int CC_ANYCOLOR = 0x100;

    [StructLayout(LayoutKind.Sequential)]
    private struct CHOOSECOLOR
    {
        public int lStructSize;
        public System.IntPtr hwndOwner;
        public System.IntPtr hInstance;
        public uint rgbResult;
        public System.IntPtr lpCustColors;
        public uint flags;
        public System.IntPtr lCustData;
        public System.IntPtr lpfnHook;
        public string? lpTemplateName;
    }

    [DllImport("comdlg32.dll", CharSet = CharSet.Auto)]
    private static extern bool ChooseColor(ref CHOOSECOLOR lpcc);

    private static readonly uint[] DefaultCustomColors = new uint[16]
    {
        0xFFFFFF, 0x000000, 0xFF0000, 0x00FF00,
        0x0000FF, 0xFFFF00, 0xFF00FF, 0x00FFFF,
        0x808080, 0x800000, 0x008000, 0x000080,
        0x808000, 0x800080, 0x008080, 0xC0C0C0
    };

    public Color SelectedColor { get; private set; } = Colors.White;
    public bool Result { get; private set; }

    public bool ShowDialog(System.Windows.Window owner)
    {
        var custColors = new uint[16];
        DefaultCustomColors.CopyTo(custColors, 0);

        var custColorsHandle = GCHandle.Alloc(custColors, GCHandleType.Pinned);

        try
        {
            var c = new CHOOSECOLOR
            {
                lStructSize = Marshal.SizeOf<CHOOSECOLOR>(),
                hwndOwner = new System.Windows.Interop.WindowInteropHelper(owner).Handle,
                rgbResult = 0x00FF00,
                lpCustColors = custColorsHandle.AddrOfPinnedObject(),
                flags = CC_RGBINIT | CC_FULLOPEN | CC_ANYCOLOR
            };

            Result = ChooseColor(ref c);
            if (Result)
            {
                uint rgb = c.rgbResult;
                byte r = (byte)(rgb & 0xFF);
                byte g = (byte)((rgb >> 8) & 0xFF);
                byte b = (byte)((rgb >> 16) & 0xFF);
                SelectedColor = Color.FromRgb(r, g, b);
            }
        }
        finally
        {
            custColorsHandle.Free();
        }

        return Result;
    }
}