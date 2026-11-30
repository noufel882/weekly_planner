

namespace Weekly_Planner
{
    /// <summary>
    /// Provides the application entry point and initializes the Windows Forms runtime.
    /// </summary>
    internal static class Program
    {

        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            
            ApplicationConfiguration.Initialize();

            frmMain? mainForm;

            if (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
            {
                mainForm = frmMain.CreateFromFile(args[0]);

                if (mainForm is null)
                    return;
            }
            else
            {
                mainForm = frmMain.CreateFromLastPlan();
            }

            Application.Run(mainForm);
        }
    }
}