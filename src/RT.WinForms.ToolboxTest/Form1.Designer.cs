namespace RT.WinForms.ToolboxTest;

partial class Form1
{
    private System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            components?.Dispose();

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1100, 700);
        Name = "Form1";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "RT WinForms Toolbox Test - Drag controls from Toolbox here";

        ResumeLayout(false);
    }
}
