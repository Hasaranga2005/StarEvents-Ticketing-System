using Microsoft.AspNetCore.Mvc;
using StarEventsTicketingSystem.Services;

public class BookingController : Controller
{
    private readonly IQRService _qrService;

    public BookingController(IQRService qrService)
    {
        _qrService = qrService;
    }

    public IActionResult GenerateTicket(int bookingId)
    {
        string qrContent = $"BookingID:{bookingId}|IssuedAt:{DateTime.Now}";
        string qrCodeImage = _qrService.GenerateQRCode(qrContent);

        ViewBag.QRCodeImage = qrCodeImage;
        return View();
    }
}
