-- Estrela do card do Catalogo: marca todas as cores do modelo.
INSERT INTO TBT_ITEM_ATENDIMENTO (CodAtendimento, CodProduto, CtrlDataOperacao)
SELECT @CodAtendimento, P.CodProduto, @CtrlDataOperacao
FROM TBT_PRODUTO P
WHERE P.CodModelo = @CodModelo
  AND NOT EXISTS (SELECT 1 FROM TBT_ITEM_ATENDIMENTO IA WHERE IA.CodAtendimento = @CodAtendimento AND IA.CodProduto = P.CodProduto);
