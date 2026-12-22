using System;
using System.Windows.Forms;

public class MonthOnlyDateTimePicker : DateTimePicker
{
    public MonthOnlyDateTimePicker()
    {
        Format = DateTimePickerFormat.Custom;
        CustomFormat = "yyyy-MM";
        ShowUpDown = true;
        ValueChanged += MonthOnlyDateTimePicker_ValueChanged;
    }

    private void MonthOnlyDateTimePicker_ValueChanged(object sender, EventArgs e)
    {
        var selectedDate = Value;
        if (selectedDate.Day != 1)
        {
            Value = new DateTime(selectedDate.Year, selectedDate.Month, 1);
        }
    }
}
