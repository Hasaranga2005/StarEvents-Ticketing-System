using QRCoder;
using System;
using System.IO;

namespace StarEventsTicketingSystem.Services
{
    public interface IQRService
    {
        string GenerateQRCode(string content);
    }

    public class QRService : IQRService
    {
        public string GenerateQRCode(string content)
        {
            if (string.IsNullOrEmpty(content))
                throw new ArgumentException("QR content cannot be null or empty.");

            // Create QR data
            QRCodeGenerator qrGenerator = new QRCodeGenerator();
            QRCodeData qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);

            // Render to PNG 
            PngByteQRCode qrCode = new PngByteQRCode(qrCodeData);
            byte[] qrCodeBytes = qrCode.GetGraphic(20); 

            var base64 = Convert.ToBase64String(qrCodeBytes);
            return $"data:image/png;base64,{base64}";
        }
    }
}
