namespace UltronJarvis;

internal sealed class RiskManagerForm : Form
{
    private readonly NumericUpDown _startBalance = MakeInput(50, 1, 1_000_000, 2, 1);
    private readonly NumericUpDown _targetBalance = MakeInput(300, 1, 1_000_000, 2, 1);
    private readonly NumericUpDown _days = MakeInput(15, 1, 365, 0, 1);
    private readonly NumericUpDown _payout = MakeInput(80, 1, 99, 1, 1);
    private readonly NumericUpDown _riskPercent = MakeInput(1, 0.1m, 10, 1, 0.1m);
    private readonly Label _summary = new() { AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 12) };
    private readonly Label _riskSummary = new() { AutoSize = true, ForeColor = Color.Gainsboro };
    private readonly ListView _schedule = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        GridLines = true,
        BackColor = Color.FromArgb(12, 16, 26),
        ForeColor = Color.Gainsboro
    };

    public RiskManagerForm()
    {
        Text = "Binary Options - Risk Tracker";
        Size = new Size(760, 700);
        MinimumSize = new Size(650, 560);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(12, 16, 26);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);

        var inputs = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 4,
            Padding = new Padding(16),
            BackColor = Color.FromArgb(20, 28, 43)
        };
        inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        AddField(inputs, "Start ($)", _startBalance, 0, 0);
        AddField(inputs, "Goal ($)", _targetBalance, 1, 0);
        AddField(inputs, "Days", _days, 2, 0);
        AddField(inputs, "Payout (%)", _payout, 3, 0);
        AddField(inputs, "Risk / trade (%)", _riskPercent, 0, 1);

        var summaryPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(18, 12, 12, 12),
            WrapContents = false
        };
        summaryPanel.Controls.Add(_summary);
        summaryPanel.Controls.Add(_riskSummary);
        var warning = new Label
        {
            Text = "Illustration only—not a forecast or trading recommendation. Binary options can lose the full stake. No schedule or strategy guarantees a target.",
            AutoSize = true,
            MaximumSize = new Size(700, 0),
            ForeColor = Color.FromArgb(255, 204, 128),
            Padding = new Padding(0, 8, 0, 6)
        };
        summaryPanel.Controls.Add(warning);

        _schedule.Columns.Add("Day", 90);
        _schedule.Columns.Add("Hypothetical balance", 220);
        _schedule.Columns.Add("Change that day", 190);
        var schedulePanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 0, 16, 16) };
        schedulePanel.Controls.Add(_schedule);

        Controls.Add(schedulePanel);
        Controls.Add(summaryPanel);
        Controls.Add(inputs);

        foreach (var input in new[] { _startBalance, _targetBalance, _days, _payout, _riskPercent })
            input.ValueChanged += (_, _) => Recalculate();
        Recalculate();
    }

    private static NumericUpDown MakeInput(decimal value, decimal min, decimal max, int decimals, decimal increment) =>
        new()
        {
            Value = value,
            Minimum = min,
            Maximum = max,
            DecimalPlaces = decimals,
            Increment = increment,
            Width = 125,
            BackColor = Color.FromArgb(30, 40, 58),
            ForeColor = Color.White
        };

    private static void AddField(TableLayoutPanel panel, string label, Control control, int column, int row)
    {
        var cell = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(4, 3, 4, 8)
        };
        cell.Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = Color.Gainsboro });
        cell.Controls.Add(control);
        panel.Controls.Add(cell, column, row);
    }

    private void Recalculate()
    {
        var start = _startBalance.Value;
        var target = _targetBalance.Value;
        var days = (int)_days.Value;
        var payout = _payout.Value / 100m;
        var riskRate = _riskPercent.Value / 100m;
        var dailyRate = (double)(target / start);
        dailyRate = Math.Pow(dailyRate, 1d / days) - 1d;

        _summary.Text = $"${start:N2} to ${target:N2} in {days} days requires {dailyRate:P2} daily compounded growth.";

        var stake = start * riskRate;
        var fiveLossBalance = start * (decimal)Math.Pow((double)(1m - riskRate), 5);
        var breakEvenWinRate = 1m / (1m + payout);
        _riskSummary.Text =
            $"At {_riskPercent.Value:N1}% risk: ${stake:N2} stake at the starting balance; " +
            $"5 consecutive losses leave about ${fiveLossBalance:N2}. " +
            $"Break-even win rate at {_payout.Value:N1}% payout: {breakEvenWinRate:P1}.";

        _schedule.BeginUpdate();
        _schedule.Items.Clear();
        for (var day = 0; day <= days; day++)
        {
            var balance = start * (decimal)Math.Pow(1d + dailyRate, day);
            var previous = day == 0 ? 0 : start * (decimal)Math.Pow(1d + dailyRate, day - 1);
            var item = new ListViewItem(day.ToString());
            item.SubItems.Add($"${balance:N2}");
            item.SubItems.Add(day == 0 ? "—" : $"+${balance - previous:N2}");
            _schedule.Items.Add(item);
        }
        _schedule.EndUpdate();
    }
}
