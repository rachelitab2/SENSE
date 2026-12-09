namespace Sense.AiAgent.Contracts;

public sealed record ConsultaRequest(
    string Pregunta,
    string Contexto
);