using System;
using System.Windows.Forms;

namespace SportTabolo
{
    static class JudgeProgram
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (AppUpdate.TryApply(args))
                return;
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show(e.Exception.Message, "Судейский пульт", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new JudgeForm());
        }
    }
}
