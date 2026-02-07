using System.IO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MaskAl_UI.Filters;

/// <summary>
/// İstemci isteği kapatınca (sayfa yenileme, sekme kapatma, çok sık istek) oluşan
/// "The client reset the request stream" hatasını yakalar; 499 döndürüp uygulamanın çökmesini engeller.
/// </summary>
public class ClientResetExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.ExceptionHandled) return;

        var ex = context.Exception;
        var isClientReset = ex is IOException
            || (ex.Message?.Contains("client reset", StringComparison.OrdinalIgnoreCase) == true)
            || (ex.Message?.Contains("request stream", StringComparison.OrdinalIgnoreCase) == true);

        if (!isClientReset)
        {
            var inner = ex.InnerException;
            if (inner is IOException || (inner?.Message?.Contains("client reset", StringComparison.OrdinalIgnoreCase) == true))
                isClientReset = true;
        }

        if (isClientReset)
        {
            context.Result = new JsonResult(new
            {
                success = false,
                error = "İstemci bağlantıyı kapattı.",
                timestamp = DateTime.UtcNow
            })
            {
                StatusCode = 499
            };
            context.ExceptionHandled = true;
        }
    }
}
