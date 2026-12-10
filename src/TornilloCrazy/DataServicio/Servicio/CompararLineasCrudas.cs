using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DataServicio.Servicio;

public enum DecisionPie
{
    MismoProducto,
    Revisar,
    ProductoNuevo
}

public sealed record ResultadoPie
{
    public required DecisionPie Decision { get; init; }

    public required double Temperatura { get; init; }

    public required double SimilitudPosicional { get; init; }

    public required double SimilitudEdicion { get; init; }

    public required double SimilitudTokens { get; init; }

    public required double CompatibilidadNumerica { get; init; }

    public required bool ConflictoNumeroCritico { get; init; }

    public required string LineaNuevaNormalizada { get; init; }

    public required string LineaHistoricaNormalizada { get; init; }
}

public static partial class CompararLineasCrudas
{
    /*
     * Umbrales iniciales.
     *
     * IMPORTANTE:
     * Son valores de arranque. Conviene calibrarlos posteriormente
     * utilizando líneas reales del proveedor.
     */
    private const double UmbralMismoProducto = 0.88;
    private const double UmbralRevision = 0.72;

    /// <summary>
    /// Devuelve true solamente cuando PIE considera que ambas líneas
    /// representan el mismo producto con confianza suficiente.
    /// </summary>
    public static bool EsLaMismaLineaLogica(
        string lineaNueva,
        string lineaHistorica)
    {
        ResultadoPie resultado = Comparar(lineaNueva, lineaHistorica);

        return resultado.Decision == DecisionPie.MismoProducto;
    }

    /// <summary>
    /// Compara una línea entrante con una línea histórica del mismo proveedor.
    /// </summary>
    public static ResultadoPie Comparar(
        string lineaNueva,
        string lineaHistorica)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(lineaNueva);
        ArgumentException.ThrowIfNullOrWhiteSpace(lineaHistorica);

        string nuevaLimpia = PrepararLinea(lineaNueva);
        string historicaLimpia = PrepararLinea(lineaHistorica);

        if (nuevaLimpia.Length == 0 || historicaLimpia.Length == 0)
        {
            return CrearResultadoVacio(nuevaLimpia, historicaLimpia);
        }

        // Atajo: tras quitar precios y normalizar, son idénticas.
        if (string.Equals(
                nuevaLimpia,
                historicaLimpia,
                StringComparison.Ordinal))
        {
            return new ResultadoPie
            {
                Decision = DecisionPie.MismoProducto,
                Temperatura = 1.0,
                SimilitudPosicional = 1.0,
                SimilitudEdicion = 1.0,
                SimilitudTokens = 1.0,
                CompatibilidadNumerica = 1.0,
                ConflictoNumeroCritico = false,
                LineaNuevaNormalizada = nuevaLimpia,
                LineaHistoricaNormalizada = historicaLimpia
            };
        }

        double posicion = CalcularSimilitudPosicional(
            nuevaLimpia,
            historicaLimpia);

        double edicion = CalcularSimilitudLevenshtein(
            nuevaLimpia,
            historicaLimpia);

        double tokens = CalcularSimilitudTokens(
            nuevaLimpia,
            historicaLimpia);

        double numeros = CalcularCompatibilidadNumerica(
            nuevaLimpia,
            historicaLimpia);

        bool conflictoCritico = HayConflictoNumericoCritico(
            nuevaLimpia,
            historicaLimpia);

        /*
         * La similitud por edición tiene mayor peso porque tolera que
         * desaparezca una columna o prefijo y se desplace todo el texto.
         *
         * La similitud posicional conserva la idea original de comparar
         * el carácter N con el carácter N.
         */
        double temperatura =
            (posicion * 0.20) +
            (edicion * 0.35) +
            (tokens * 0.30) +
            (numeros * 0.15);

        /*
         * Dos productos pueden parecerse muchísimo:
         *
         * INTERRUPTOR 40031 1P 220V 10A
         * INTERRUPTOR 40032 1P 220V 10A
         *
         * Por eso un conflicto en un número largo recibe penalización.
         */
        if (conflictoCritico)
        {
            temperatura -= 0.15;
        }

        temperatura = Math.Clamp(temperatura, 0.0, 1.0);

        DecisionPie decision = DeterminarDecision(
            temperatura,
            conflictoCritico,
            numeros);

        return new ResultadoPie
        {
            Decision = decision,
            Temperatura = temperatura,
            SimilitudPosicional = posicion,
            SimilitudEdicion = edicion,
            SimilitudTokens = tokens,
            CompatibilidadNumerica = numeros,
            ConflictoNumeroCritico = conflictoCritico,
            LineaNuevaNormalizada = nuevaLimpia,
            LineaHistoricaNormalizada = historicaLimpia
        };
    }

    private static DecisionPie DeterminarDecision(
        double temperatura,
        bool conflictoCritico,
        double compatibilidadNumerica)
    {
        /*
         * Aunque la temperatura sea alta, no afirmamos automáticamente
         * que sea el mismo producto si cambió un número crítico.
         */
        if (!conflictoCritico &&
            compatibilidadNumerica >= 0.70 &&
            temperatura >= UmbralMismoProducto)
        {
            return DecisionPie.MismoProducto;
        }

        if (temperatura >= UmbralRevision)
        {
            return DecisionPie.Revisar;
        }

        return DecisionPie.ProductoNuevo;
    }

    private static string PrepararLinea(string linea)
    {
        string sinPrecios = QuitarPreciosFinales(linea);
        string sinAcentos = QuitarAcentos(sinPrecios);
        string mayusculas = sinAcentos.ToUpperInvariant();

        /*
         * Unificamos separadores visualmente equivalentes.
         * No eliminamos "/" porque es importante para medidas como 1/2.
         */
        mayusculas = mayusculas
            .Replace('–', '-')
            .Replace('—', '-')
            .Replace('_', ' ');

        // Rodeamos separadores relevantes con espacios.
        mayusculas = Regex.Replace(
            mayusculas,
            @"\s*([;\-/()])\s*",
            " $1 ");

        // Eliminamos caracteres extraños, pero conservamos los técnicos.
        mayusculas = Regex.Replace(
            mayusculas,
            @"[^A-Z0-9;/().+\-\s]",
            " ");

        // Todas las secuencias de espacios quedan como un solo espacio.
        mayusculas = EspaciosRegex
            .Replace(mayusculas, " ")
            .Trim();

        return mayusculas;
    }

    /// <summary>
    /// Elimina solamente columnas numéricas consecutivas situadas
    /// al final de una línea separada por punto y coma.
    ///
    /// Requiere al menos dos columnas de precio para evitar quitar
    /// accidentalmente cantidades o presentaciones como "50".
    /// </summary>
    private static string QuitarPreciosFinales(string linea)
    {
        string[] columnas = linea.Split(
            ';',
            StringSplitOptions.None);

        if (columnas.Length < 3)
        {
            return linea;
        }

        int primeraColumnaVolatil = columnas.Length;
        int cantidadPreciosFinales = 0;

        for (int i = columnas.Length - 1; i >= 0; i--)
        {
            if (!EsPrecioProbable(columnas[i]))
            {
                break;
            }

            primeraColumnaVolatil = i;
            cantidadPreciosFinales++;
        }

        /*
         * No quitamos una sola columna numérica porque podría tratarse
         * de una cantidad por caja, medida o parte de la identidad.
         */
        if (cantidadPreciosFinales < 2)
        {
            return linea;
        }

        return string.Join(
            ';',
            columnas.Take(primeraColumnaVolatil));
    }

    private static bool EsPrecioProbable(string valor)
    {
        valor = valor.Trim();

        if (valor.Length == 0)
        {
            return false;
        }

        // Formato habitual: 626.25
        if (decimal.TryParse(
                valor,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out _))
        {
            return true;
        }

        // Permite formato decimal con coma: 626,25
        return decimal.TryParse(
            valor,
            NumberStyles.Number,
            CultureInfo.GetCultureInfo("es-ES"),
            out _);
    }

    /// <summary>
    /// Idea original de "el carácter número 10 debe ser el mismo".
    /// Es útil cuando el formato del proveedor se mantiene estable.
    /// </summary>
    private static double CalcularSimilitudPosicional(
        string izquierda,
        string derecha)
    {
        int longitudMayor = Math.Max(
            izquierda.Length,
            derecha.Length);

        if (longitudMayor == 0)
        {
            return 1.0;
        }

        int longitudMenor = Math.Min(
            izquierda.Length,
            derecha.Length);

        int coincidencias = 0;

        for (int i = 0; i < longitudMenor; i++)
        {
            if (izquierda[i] == derecha[i])
            {
                coincidencias++;
            }
        }

        return (double)coincidencias / longitudMayor;
    }

    /// <summary>
    /// Tolera inserciones, eliminaciones y desplazamientos.
    /// </summary>
    private static double CalcularSimilitudLevenshtein(
        string izquierda,
        string derecha)
    {
        if (izquierda == derecha)
        {
            return 1.0;
        }

        if (izquierda.Length == 0 || derecha.Length == 0)
        {
            return 0.0;
        }

        // Dejamos la cadena más corta como segunda dimensión.
        if (izquierda.Length < derecha.Length)
        {
            (izquierda, derecha) = (derecha, izquierda);
        }

        int[] anterior = new int[derecha.Length + 1];
        int[] actual = new int[derecha.Length + 1];

        for (int j = 0; j <= derecha.Length; j++)
        {
            anterior[j] = j;
        }

        for (int i = 1; i <= izquierda.Length; i++)
        {
            actual[0] = i;

            for (int j = 1; j <= derecha.Length; j++)
            {
                int coste = izquierda[i - 1] == derecha[j - 1]
                    ? 0
                    : 1;

                actual[j] = Math.Min(
                    Math.Min(
                        actual[j - 1] + 1,
                        anterior[j] + 1),
                    anterior[j - 1] + coste);
            }

            (anterior, actual) = (actual, anterior);
        }

        int distancia = anterior[derecha.Length];
        int longitudMayor = Math.Max(
            izquierda.Length,
            derecha.Length);

        return 1.0 - ((double)distancia / longitudMayor);
    }

    private static double CalcularSimilitudTokens(
        string izquierda,
        string derecha)
    {
        HashSet<string> tokensIzquierda = ObtenerTokens(izquierda);
        HashSet<string> tokensDerecha = ObtenerTokens(derecha);

        if (tokensIzquierda.Count == 0 && tokensDerecha.Count == 0)
        {
            return 1.0;
        }

        if (tokensIzquierda.Count == 0 || tokensDerecha.Count == 0)
        {
            return 0.0;
        }

        int interseccion = tokensIzquierda
            .Intersect(tokensDerecha, StringComparer.Ordinal)
            .Count();

        int union = tokensIzquierda
            .Union(tokensDerecha, StringComparer.Ordinal)
            .Count();

        return union == 0
            ? 0.0
            : (double)interseccion / union;
    }

    private static double CalcularCompatibilidadNumerica(
        string izquierda,
        string derecha)
    {
        HashSet<string> numerosIzquierda = ObtenerNumeros(izquierda);
        HashSet<string> numerosDerecha = ObtenerNumeros(derecha);

        if (numerosIzquierda.Count == 0 &&
            numerosDerecha.Count == 0)
        {
            return 1.0;
        }

        /*
         * Si una línea omitió cierta información, no castigamos como
         * si todos los números fueran distintos. Medimos cuánto de la
         * colección menor está incluido en la colección mayor.
         */
        int cantidadMenor = Math.Min(
            numerosIzquierda.Count,
            numerosDerecha.Count);

        if (cantidadMenor == 0)
        {
            return 0.50;
        }

        int coincidencias = numerosIzquierda
            .Intersect(numerosDerecha, StringComparer.Ordinal)
            .Count();

        return (double)coincidencias / cantidadMenor;
    }

    private static bool HayConflictoNumericoCritico(
        string izquierda,
        string derecha)
    {
        /*
         * Consideramos críticos los números de al menos cuatro dígitos.
         * Ejemplo: códigos o modelos como 40031 y 40032.
         */
        HashSet<string> criticosIzquierda = ObtenerNumeros(izquierda)
            .Where(numero => numero.Length >= 4)
            .ToHashSet(StringComparer.Ordinal);

        HashSet<string> criticosDerecha = ObtenerNumeros(derecha)
            .Where(numero => numero.Length >= 4)
            .ToHashSet(StringComparer.Ordinal);

        if (criticosIzquierda.Count == 0 ||
            criticosDerecha.Count == 0)
        {
            return false;
        }

        /*
         * Existe conflicto si ambos textos contienen números largos,
         * pero no comparten ninguno.
         */
        return !criticosIzquierda.Overlaps(criticosDerecha);
    }

    private static HashSet<string> ObtenerTokens(string texto)
    {
        return TokenRegex
            .Matches(texto)
            .Select(match => match.Value)
            .Where(token => token.Length > 0)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static HashSet<string> ObtenerNumeros(string texto)
    {
        return NumeroRegex
            .Matches(texto)
            .Select(match => match.Value)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static string QuitarAcentos(string valor)
    {
        string normalizado = valor.Normalize(
            NormalizationForm.FormD);

        var resultado = new StringBuilder(normalizado.Length);

        foreach (char caracter in normalizado)
        {
            UnicodeCategory categoria =
                CharUnicodeInfo.GetUnicodeCategory(caracter);

            if (categoria != UnicodeCategory.NonSpacingMark)
            {
                resultado.Append(caracter);
            }
        }

        return resultado
            .ToString()
            .Normalize(NormalizationForm.FormC);
    }

    private static ResultadoPie CrearResultadoVacio(
        string nueva,
        string historica)
    {
        return new ResultadoPie
        {
            Decision = DecisionPie.ProductoNuevo,
            Temperatura = 0,
            SimilitudPosicional = 0,
            SimilitudEdicion = 0,
            SimilitudTokens = 0,
            CompatibilidadNumerica = 0,
            ConflictoNumeroCritico = false,
            LineaNuevaNormalizada = nueva,
            LineaHistoricaNormalizada = historica
        };
    }

    private static readonly Regex EspaciosRegex =
        new(@"\s+", RegexOptions.Compiled);

    private static readonly Regex TokenRegex =
        new(@"[A-Z0-9]+(?:[/.-][A-Z0-9]+)*", RegexOptions.Compiled);

    private static readonly Regex NumeroRegex =
        new(@"\d+(?:[/.]\d+)?", RegexOptions.Compiled);

}
