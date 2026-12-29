-- Carrinhos que impedem fechar o atendimento: em digitacao (1) e criticados (99) que ainda nao viraram pedido.
SELECT COUNT(*)
FROM TBT_CARRINHO C
INNER JOIN TBT_ATENDIMENTO A ON A.CodAtendimento = @CodAtendimento
WHERE (
	(C.CodSituacaoPedido IN ('1', '99') AND C.CodAtendimento = A.CodAtendimento)
	OR (
		C.CodSituacaoPedido = '99'
		AND CAST(C.CodUsuario AS INTEGER) = CAST(A.CodUsuario AS INTEGER)
		AND EXISTS (SELECT 1 FROM TBT_ATENDIMENTO_CLIENTE AC WHERE AC.CodAtendimento = A.CodAtendimento AND AC.CodPessoaCliente = C.CodPessoaCliente)
	)
)
AND NOT (C.CodSituacaoPedido = '99' AND EXISTS (SELECT 1 FROM TBT_PEDIDO PED WHERE PED.CodPedido = C.CodCarrinho));
