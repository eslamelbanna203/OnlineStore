namespace FinalProject.Models;

public static class ArabicLabelExtensions
{
    public static string ToArabicLabel(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "قيد الانتظار",
        OrderStatus.Confirmed => "تم التأكيد",
        OrderStatus.Shipped => "تم الشحن",
        OrderStatus.Delivered => "تم التوصيل",
        OrderStatus.Cancelled => "ملغي",
        _ => status.ToString()
    };

    public static string ToArabicLabel(this SellerRequestStatus status) => status switch
    {
        SellerRequestStatus.Pending => "قيد المراجعة",
        SellerRequestStatus.Approved => "مقبول",
        SellerRequestStatus.Rejected => "مرفوض",
        _ => status.ToString()
    };
}
