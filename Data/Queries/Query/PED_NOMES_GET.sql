-- Nomes que acompanham os codigos na planilha.
SELECT CLI.CNPJ, CLI.RazaoSocial, CLI.NomeFantasia, CLI.Telefone1 AS Telefone,
       (SELECT Descricao FROM TBT_CONDICAO_PAGAMENTO WHERE CodCondicaoPagamento = @CodCondicaoPagamento) AS CondicaoPagamento,
       (SELECT Nome FROM TBT_PESSOA WHERE CodPessoa = @CodPessoaRepresentante) AS Representante,
       (SELECT Nome FROM TBT_PESSOA WHERE CodPessoa = @CodPessoaPreposto) AS Preposto,
       (SELECT Descricao FROM TBT_TIPO_PEDIDO WHERE CodTipoPedido = @CodTipoPedido) AS TipoPedido
  FROM (SELECT 1) LEFT JOIN TBT_CLIENTE CLI ON CLI.CodPessoaCliente = @CodPessoaCliente LIMIT 1;
