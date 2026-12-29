-- So um atendimento fica em uso: e o que o app reabre na proxima entrada.
UPDATE TBT_ATENDIMENTO SET IndAberto = CASE WHEN CodAtendimento = @CodAtendimento THEN 1 ELSE 0 END;
