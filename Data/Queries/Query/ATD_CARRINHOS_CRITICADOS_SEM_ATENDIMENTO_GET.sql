SELECT C.CodCarrinho, C.CodPessoaCliente, C.CodPessoaPreposto, C.CodPessoaRepresentante,
       C.CodTabelaPreco, C.CodCondicaoPagamento,
       CLI.RazaoSocial, CLI.NomeFantasia, IFNULL(CLI.PermiteAjustePreco, 0) AS PermiteAjustePreco
FROM TBT_CARRINHO C
LEFT JOIN TBT_CLIENTE CLI ON CLI.CodPessoaCliente = C.CodPessoaCliente
WHERE C.CodUsuario = @CodUsuario
  AND C.CodSituacaoPedido = '99'
  AND IFNULL(C.CodPessoaCliente, '') <> ''
  AND NOT EXISTS (SELECT 1 FROM TBT_PEDIDO P WHERE P.CodPedido = C.CodCarrinho)
  AND NOT EXISTS (SELECT 1 FROM TBT_ATENDIMENTO_CLIENTE AC WHERE AC.CodPessoaCliente = C.CodPessoaCliente)
ORDER BY C.CodCarrinho;
