namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    // Errores esperados de Logística. LogisticaExceptionFilter los convierte en respuesta { message }.

    /// <summary>404: el registro no existe.</summary>
    public class LogisticaNoEncontradoException : Exception
    {
        public LogisticaNoEncontradoException(string message) : base(message) { }
    }

    /// <summary>409: el estado actual no permite la acción (por ejemplo, confirmar una gira cancelada).</summary>
    public class LogisticaConflictoException : Exception
    {
        public LogisticaConflictoException(string message) : base(message) { }
    }

    /// <summary>403: la acción pide un permiso que depende de los datos (por ejemplo, captura manual).</summary>
    public class LogisticaProhibidoException : Exception
    {
        public LogisticaProhibidoException(string message) : base(message) { }
    }

    /// <summary>422: regla de negocio (galones mayores que el tanque, km menor al último, documento que no coincide…).</summary>
    public class LogisticaReglaException : Exception
    {
        public LogisticaReglaException(string message) : base(message) { }
    }

    /// <summary>422 con la lista de bloqueos: { message, bloqueos }.</summary>
    public class LogisticaBloqueosException : LogisticaReglaException
    {
        public IReadOnlyList<string> Bloqueos { get; }

        public LogisticaBloqueosException(string message, IReadOnlyList<string> bloqueos) : base(message) => Bloqueos = bloqueos;
    }
}
