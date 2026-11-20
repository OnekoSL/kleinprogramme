namespace Hanse.WinForms;
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            using var form = new MainForm();
            if (args.Contains("--smoke")) { Console.WriteLine("Smoke OK"); return 0; }
            if (args.Length == 2 && args[0] == "--ui-check") { form.OberflaechePruefen(args[1]); return 0; }
            Application.Run(form); return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            if (args.Length == 0) MessageBox.Show(ex.Message, "Hanse konnte nicht starten", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
