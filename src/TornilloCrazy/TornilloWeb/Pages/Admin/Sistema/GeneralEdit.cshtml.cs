using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Serilog;

namespace TornilloWeb.Pages.Admin.Sistema
{
    public class GeneralEditModel : PageModel
    {
        private readonly Serilog.ILogger _log = Log.ForContext<GeneralEditModel>();
        public string? MensajeError { get; private set; }

        public void OnGet()
        {
            try
            {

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
