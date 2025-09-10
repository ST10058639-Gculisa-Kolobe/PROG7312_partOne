using System.Windows.Forms;

namespace GovernmentServices
{
    internal partial class PageThree : PageBase
    {
        public PageThree() : base("Service Request Status")
        {
            var body = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Service Request Status",
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            };
            Controls.Add(body);

            BackRequested += () => { };
        }
    }
}
