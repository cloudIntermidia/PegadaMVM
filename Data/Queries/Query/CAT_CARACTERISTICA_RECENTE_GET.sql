-- Reserva quando nenhum diferencial do modelo casa com o idioma: o mais recente.
SELECT C.CodCaracteristica AS CodCaracteristica, C.Imagem AS Imagem
FROM TBT_MODELO_CARACTERISTICA MC
CROSS JOIN TBT_CARACTERISTICA C ON C.CodCaracteristica = CAST(MC.CodCaracteristica AS TEXT)
WHERE MC.CodModelo = @CodModelo
ORDER BY C.ID DESC
LIMIT 1;
