SELECT F.CodFabrica
FROM TBT_LINHA L
INNER JOIN TBT_FABRICA F ON F.CodFabrica = L.CodFabrica
WHERE L.CodLinha = @CodLinha;
