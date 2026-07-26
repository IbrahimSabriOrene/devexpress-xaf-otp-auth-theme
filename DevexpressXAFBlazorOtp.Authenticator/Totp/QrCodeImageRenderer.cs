using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.BarCode;
using DevExpress.XtraReports.UI;

namespace DevexpressXAFBlazorOtp.Authenticator.Totp;

// Renders a QR code to PNG using DevExpress's own barcode engine (XRBarCode +
// QRCodeGenerator, normally used inside XtraReports) instead of a third-party QR library,
// via a throwaway single-control report exported headlessly to an image stream.
public static class QrCodeImageRenderer {
    private const int SizeHundredthsOfInch = 400;

    public static byte[] RenderPng(string content) {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        var barCode = new XRBarCode {
            Symbology = new QRCodeGenerator {
                CompactionMode = QRCodeCompactionMode.Byte,
                ErrorCorrectionLevel = QRCodeErrorCorrectionLevel.M,
                Version = QRCodeVersion.AutoVersion
            },
            Text = content,
            // The barcode engine prints its Text under the symbol by default. That text is the
            // full otpauth:// URI, i.e. the shared secret in the clear - never render it.
            // ManualEntryKey already exposes the secret deliberately, in a field the user can copy.
            ShowText = false,
            AutoModule = true,
            WidthF = SizeHundredthsOfInch,
            HeightF = SizeHundredthsOfInch
        };

        var detailBand = new DetailBand { HeightF = SizeHundredthsOfInch };
        detailBand.Controls.Add(barCode);

        using var report = new XtraReport {
            Margins = new DXMargins(0, 0, 0, 0),
            PaperKind = DXPaperKind.Custom,
            PageWidth = SizeHundredthsOfInch,
            PageHeight = SizeHundredthsOfInch,
        };
        report.Bands.Add(detailBand);

        using var stream = new MemoryStream();
        report.ExportToImage(stream, new ImageExportOptions {
            Format = System.Drawing.Imaging.ImageFormat.Png
        });
        return stream.ToArray();
    }
}
