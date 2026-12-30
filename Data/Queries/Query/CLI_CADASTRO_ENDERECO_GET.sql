-- Endereco de cobranca (Cobranca = 1) ou o principal do cliente.
SELECT Endereco, Numero, Complemento, Bairro, Cidade, UF, CEP, Telefone, Fax
FROM TBT_ENDERECO_CLIENTE
WHERE CodPessoaCliente = @CodPessoaCliente
  AND CASE WHEN @Cobranca = 1 THEN IndCobranca ELSE IndPrincipal END = 1
LIMIT 1;
