using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Serilog;
using System.Diagnostics;

namespace TornilloWeb.Pages
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [IgnoreAntiforgeryToken]
    public class ErrorModel : PageModel
    {
        private readonly Serilog.ILogger _log = Log.ForContext<ErrorModel>();
        public string? MensajeError { get; private set; }
        public string? RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

        public void OnGet()
        {
            try
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

            }
            catch (Exception ex)
            {
                if (ex is InvalidOperationException or KeyNotFoundException)
                {
                    _log.Warning(ex, "Operación de negocio rechazada en {Handler}: {Motivo}", "OnGet", ex.Message);
                    MensajeError = ex.Message;
                }
                else
                {
                    _log.Error(ex, "Error inesperado en {Handler}.", "OnGet");
                    MensajeError = "Ocurrió un error inesperado. Intente nuevamente.";
                }
                return;
            }
        }
    }

}
