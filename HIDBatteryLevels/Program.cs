using HidSharp;
using HidSharp.Reports;
using System.Diagnostics;

var list = DeviceList.Local;

const int RAZER_VID = 0x1532;
const int NAGA_V2_HYPERSPEED_PID = 0x00B4; // 180 decimal

var stopwatch = Stopwatch.StartNew();
var hidDeviceList = list.GetHidDevices()
    .Where(d => d.VendorID == RAZER_VID && d.ProductID == NAGA_V2_HYPERSPEED_PID)
    .ToArray();

var nagaControl = hidDeviceList.First(d =>
    d.VendorID == RAZER_VID &&
    d.ProductID == NAGA_V2_HYPERSPEED_PID &&
    d.GetMaxFeatureReportLength() > 0);

Console.WriteLine("Device List:");

try
{
    Console.WriteLine("----");
    Console.WriteLine($"Path: {nagaControl.DevicePath}");
    Console.WriteLine($"Product: {nagaControl.GetProductName()}");
    Console.WriteLine($"Manufacturer: {nagaControl.GetManufacturer()}");
    Console.WriteLine($"Input Report Length: {nagaControl.GetMaxInputReportLength()}");
    Console.WriteLine($"Output Report Length: {nagaControl.GetMaxOutputReportLength()}");
    Console.WriteLine($"Feature Report Length: {nagaControl.GetMaxFeatureReportLength()}");
}
catch (Exception ex)
{
    Console.WriteLine($"An error occurred while retrieving device information: {ex.Message}");
}