#pragma warning disable WFO1000 // disabled warnings for this file

using System.Text.Json;
using Weekly_Planner.Controls;
using Weekly_Planner.Models;

namespace Weekly_Planner
{
    /// <summary>
    /// Represents the main weekly planner window and coordinates its day panels and summary values.
    /// </summary>
    public partial class frmMain : Form
    {
        private int _taskCount = 0;
        private int _totalPlannedTime = 0;
        private int _plannedDays = 0;

        private string _planPath = string.Empty;

        private bool _planSaved = true;

        /// <summary>
        /// Gets or sets the total number of activities across all planned days.
        /// </summary>
        /// <value>The number of activities.</value>
        public int TasksCount
        {
            get => _taskCount;
            set
            {
                _taskCount = value;
                lblActivitiesCount.Text = _taskCount.ToString();
            }
        }
        /// <summary>
        /// Gets or sets the number of days that contain at least one activity.
        /// </summary>
        /// <value>The number of planned days, displayed as part of a seven-day week.</value>
        public int PlanningDays
        {
            get => _plannedDays;
            set
            {
                _plannedDays = value;
                lblPlannedDays.Text = "7/" + _plannedDays;
            }
        }

        /// <summary>
        /// Gets or sets the total planned time in minutes.
        /// </summary>
        /// <value>The total planned duration formatted and displayed by the main form.</value>
        public int TotalPlannedTime
        {
            get => _totalPlannedTime;
            set
            {
                _totalPlannedTime = value;
                var time = TimeSpan.FromMinutes(_totalPlannedTime);
                lblTotalTime.Text = $" يوم {time.Days} " + $" ساعة {time.Hours} " + $" دقيقة {time.Minutes} ";
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="frmMain"/> class.
        /// </summary>
        private frmMain()
        {
            InitializeComponent();
            this.Text = "Untitled Plan";
            this.KeyPreview = true;


        }

        public static frmMain CreateEmpty()
        {
            return new frmMain();
        }

        public static frmMain? CreateFromFile(string path)
        {
            var form = new frmMain();

            if (!form.LoadPlan(path))
            {
                form.Dispose();
                return null;
            }

            return form;
        }

        public static frmMain CreateFromLastPlan()
        {
            var form = new frmMain();

            form.Shown += form.frmMain_Shown!;

            return form;
        }

        private void frmMain_Shown(object sender, EventArgs e)
        {
            string lastPlanPath = Properties.Settings.Default.PlanPath;
            if (!string.IsNullOrWhiteSpace(lastPlanPath))
            {
                if (!LoadPlan(lastPlanPath))
                {
                    _planPath = "";
                    Properties.Settings.Default.PlanPath = "";
                    Properties.Settings.Default.Save();
                }
                else
                {
                    _planPath = lastPlanPath;
                }
            }
        }

        /// <summary>
        /// Recalculates the summary displayed in the main window.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The event data.</param>
        private void UpdateStatus(object sender, EventArgs e)
        {
            TotalPlannedTime = WeekTable.Controls.OfType<DayPanel>().Sum(day => day.TotalPlannedTime);
            TasksCount = WeekTable.Controls.OfType<DayPanel>().Sum(day => day.TasksCount);
            PlanningDays = WeekTable.Controls.OfType<DayPanel>().Count(day => day.TasksCount > 0);
            MarkedAsUnsaved();
        }


        /// <summary>
        /// Prompts the user to choose a JSON file and exports all day plans.
        /// </summary>
        /// <param name="sender">The export button that raised the event.</param>
        /// <param name="e">The event data.</param>
        private void btnSave_Click(object sender, EventArgs e)
        {
            var savePath = string.Empty;
            if (string.IsNullOrWhiteSpace(_planPath))
            {
                using SaveFileDialog dialog = new();
                dialog.Title = "تخزين الخطة";
                dialog.FileName = "Plan.weeklyPlanner";
                dialog.Filter = "Week Plan Files (*.weeklyPlanner)|*.weeklyPlanner|All Files (*.*)|*.*";
                dialog.DefaultExt = "weeklyPlanner";
                dialog.AddExtension = true;
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                dialog.OverwritePrompt = true;
                dialog.CheckPathExists = true;

                if (dialog.ShowDialog() != DialogResult.OK)
                    return;
                savePath = dialog.FileName;
            }
            else
                savePath = _planPath;

            SavePlan(savePath);
        }

        /// <summary>
        /// Prompts the user to choose a JSON file and imports all day plans.
        /// </summary>
        /// <param name="sender">The import button that raised the event.</param>
        /// <param name="e">The event data.</param>
        private void btnImport_Click(object sender, EventArgs e)
        {
            //If user already open a week planner and it's not save yet
            if (!_planSaved)
            {
                var result = MessageBox.Show("انت لم تقم بحفظ الجدول الحالي ، هل تريد حفظ التعديلات ؟", "تنبيه", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (result == DialogResult.Cancel)
                    return;


                if (result == DialogResult.Yes)
                {
                    btnSave.PerformClick();
                    if (!_planSaved)
                        return;

                }

            }


            using OpenFileDialog dialog = new();
            dialog.Title = "تحميل خطة";
            dialog.Filter = "Week Plan Files (*.weeklyPlanner)|*.weeklyPlanner|All Files (*.*)|*.*";
            dialog.DefaultExt = "weeklyPlanner";
            dialog.AddExtension = true;
            dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            dialog.CheckPathExists = true;

            if (dialog.ShowDialog() != DialogResult.OK)
                return;


            var loadPath = dialog.FileName;

            LoadPlan(loadPath);
        }

        /// <summary>
        /// Loads planner data from the specified JSON file and displays it in the day panels.
        /// </summary>
        /// <param name="loadPath">The path of the JSON file to load.</param>
        private bool LoadPlan(string loadPath)
        {
            PlannerDay[] days;
            try
            {
                days = PlannerSerializer.Import(loadPath);
            }
            catch (FileNotFoundException)
            {
                MessageBox.Show(
                    "تعذر العثور على ملف الخطة. ربما تم نقله أو حذفه. يرجى اختيار ملف الخطة من جديد.",
                    "تعذر تحميل الخطة",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                MessageBox.Show(
                    "المجلد الذي توجد فيه الخطة لم يعد متاحاً. يرجى اختيار ملف الخطة من موقعه الحالي.",
                    "تعذر تحميل الخطة",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }
            catch (JsonException)
            {
                MessageBox.Show(
                    "لا يمكن استخدام هذه الخطة لأنها تالفة أو غير صالحة. يرجى اختيار ملف خطة آخر.",
                    "خطة غير صالحة",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show(
                    "تعذر الوصول إلى ملف الخطة. يرجى التأكد من إمكانية الوصول إليه ثم المحاولة مجدداً.",
                    "تعذر تحميل الخطة",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }
            catch (PathTooLongException)
            {
                MessageBox.Show(
                    "تعذر الوصول إلى الخطة لأن موقع حفظها غير صالح أو طويل جداً.",
                    "تعذر تحميل الخطة",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }
            catch (IOException)
            {
                MessageBox.Show(
                    "حدثت مشكلة أثناء قراءة الخطة. يرجى التأكد من أن الملف متاح ثم المحاولة مجدداً.",
                    "تعذر تحميل الخطة",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }

            DisplayPlan(days);
            MarkedAsSavedInPath(loadPath);
            return true;
        }


        /// <summary>
        /// Creates a plan from the current day panels and saves it to the specified JSON file.
        /// </summary>
        /// <param name="savePath">The destination path for the JSON file.</param>
        private void SavePlan(string savePath)
        {
            PlannerDay[] days =
           {
                pnlSunday.ToPlannerDay(),
                pnlMonday.ToPlannerDay(),
                pnlTuesday.ToPlannerDay(),
                pnlWednesday.ToPlannerDay(),
                pnlThursday.ToPlannerDay(),
                pnlFriday.ToPlannerDay(),
                pnlSaturday.ToPlannerDay(),

            };

            _planSaved = PlannerSerializer.Export(savePath, days);

            if (_planSaved)
            {
                MessageBox.Show("تم الحفظ بنجاح", "تم الحفظ", MessageBoxButtons.OK, MessageBoxIcon.Information);
                MarkedAsSavedInPath(savePath);
            }
            else
            {
                MessageBox.Show("فشلت عملية حفظ الجدول", "فشل الحفظ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                MarkedAsUnsaved();
            }

        }

        /// <summary>
        /// Marks the current plan as having unsaved changes and refreshes the window title.
        /// </summary>
        private void MarkedAsUnsaved()
        {
            _planSaved = false;
            UpdateTitle();
        }

        /// <summary>
        /// Marks the current plan as saved at the specified path and refreshes the window title.
        /// </summary>
        /// <param name="path">The path where the current plan was saved or loaded.</param>
        private void MarkedAsSavedInPath(string path)
        {
            _planSaved = true;
            _planPath = path;

            Properties.Settings.Default.PlanPath = _planPath;
            Properties.Settings.Default.Save();

            UpdateTitle();
        }

        /// <summary>
        /// Updates the window title to show the current file path and save state.
        /// </summary>
        private void UpdateTitle()
        {
            this.Text = _planPath + (_planSaved ? "" : " (Unsaved) ");
        }

        /// <summary>
        /// Prompts the user to save changes before the main window closes.
        /// </summary>
        /// <param name="sender">The main form that is closing.</param>
        /// <param name="e">The event data used to cancel closing when needed.</param>
        private void frmMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_planSaved)
            {
                var result = MessageBox.Show("انت لم تقم بحفظ التعديلات ، هل تريد الحفظ ؟", "حفظ التعديلات", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

                if (result == DialogResult.Cancel)
                    e.Cancel = true;

                else if (result == DialogResult.Yes)
                {
                    btnSave.PerformClick();
                    e.Cancel = !_planSaved;
                }
                else
                {
                    e.Cancel = false;
                }
            }

        }

        /// <summary>
        /// Removes all activities from the weekly day panels.
        /// </summary>
        private void Clear()
        {
            foreach (var day in WeekTable.Controls.OfType<DayPanel>())
                day.Clear();

            TotalPlannedTime = 0;
            PlanningDays = 0;
            TasksCount = 0;

        }

        /// <summary>
        /// Display the plan in the UI
        /// </summary>
        /// <param name="days">A list holds the raw details of the plan's days.</param>
        private void DisplayPlan(PlannerDay[] days)
        {
            this.Clear();

            foreach (var day in days)
            {

                switch (day.DayName)
                {
                    case DayName.Sun:
                        pnlSunday.Load(day);
                        break;

                    case DayName.Mon:
                        pnlMonday.Load(day);
                        break;

                    case DayName.Tue:
                        pnlTuesday.Load(day);
                        break;

                    case DayName.Wed:
                        pnlWednesday.Load(day);
                        break;

                    case DayName.Thu:
                        pnlThursday.Load(day);
                        break;

                    case DayName.Fri:
                        pnlFriday.Load(day);
                        break;

                    case DayName.Sat:
                        pnlSaturday.Load(day);
                        break;

                }
            }
        }

        private void frmMain_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.S)
            {
                btnSave.PerformClick();
                e.SuppressKeyPress = true;
            }
            if (e.Control && e.KeyCode == Keys.O)
            {
                btnImport.PerformClick();
                e.SuppressKeyPress = true;
            }
        }
    }
}