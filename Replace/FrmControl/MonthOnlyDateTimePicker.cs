using System;
using System.Windows.Forms;

public class MonthOnlyDateTimePicker : DateTimePicker
{
    public MonthOnlyDateTimePicker()
    {
        Format = DateTimePickerFormat.Custom;
        CustomFormat = "yyyy-MM";
        ValueChanged += MonthOnlyDateTimePicker_ValueChanged;
    }

    private void MonthOnlyDateTimePicker_ValueChanged(object sender, EventArgs e)
    {
        DateTime selectedDate = Value;
        Value = new DateTime(selectedDate.Year, selectedDate.Month, 1);
    }
}