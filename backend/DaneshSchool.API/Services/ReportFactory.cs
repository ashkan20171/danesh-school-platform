using System.Data;
using Stimulsoft.Base.Drawing;
using Stimulsoft.Report;
using Stimulsoft.Report.Components;

namespace DaneshSchool.API.Services;

public sealed class ReportFactory
{
    public StiReport Create(string reportTitle, DataTable data, IReadOnlyList<(string Caption, string Field, double Width)> columns)
    {
        var report = StiReport.CreateNewReport();
        report.ReportName = reportTitle;
        report.RegData(data.TableName, data);
        report.Dictionary.Synchronize();

        var page = report.Pages[0];
        page.Name = "ReportPage";
        page.Orientation = StiPageOrientation.Landscape;

        var headerBand = new StiHeaderBand { Name = "ReportHeader", Height = 1.05 };
        page.Components.Add(headerBand);
        var title = new StiText(new RectangleD(0, 0, 10.2, 0.55))
        {
            Name = "ReportTitle",
            Text = reportTitle,
            HorAlignment = StiTextHorAlignment.Center,
            Brush = new StiSolidBrush(System.Drawing.Color.FromArgb(22, 62, 53)),
            TextBrush = new StiSolidBrush(System.Drawing.Color.White)
        };
        headerBand.Components.Add(title);

        var headerX = 0d;
        foreach (var column in columns)
        {
            var caption = new StiText(new RectangleD(headerX, 0.58, column.Width, 0.42))
            {
                Name = "Header_" + column.Field,
                Text = column.Caption,
                HorAlignment = StiTextHorAlignment.Center,
                Brush = new StiSolidBrush(System.Drawing.Color.FromArgb(229, 238, 232)),
                TextBrush = new StiSolidBrush(System.Drawing.Color.FromArgb(22, 62, 53))
            };
            headerBand.Components.Add(caption);
            headerX += column.Width;
        }

        var dataBand = new StiDataBand
        {
            Name = "ReportData",
            DataSourceName = data.TableName,
            Height = 0.42
        };
        page.Components.Add(dataBand);

        var x = 0d;
        foreach (var column in columns)
        {
            var cell = new StiText(new RectangleD(x, 0, column.Width, 0.42))
            {
                Name = "Column_" + column.Field,
                Text = "{" + data.TableName + "." + column.Field + "}",
                HorAlignment = StiTextHorAlignment.Center
            };
            dataBand.Components.Add(cell);
            x += column.Width;
        }

        var footerBand = new StiFooterBand { Name = "ReportFooter", Height = 0.35 };
        page.Components.Add(footerBand);
        var footer = new StiText(new RectangleD(0, 0, 10.2, 0.3))
        {
            Name = "GeneratedAt",
            Text = "Generated at: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'"),
            HorAlignment = StiTextHorAlignment.Right
        };
        footerBand.Components.Add(footer);
        return report;
    }
}
