-- O cadastro alterado volta para "em digitacao", para ser transmitido de novo.
UPDATE TBT_CLIENTE SET CodSituacaoCliente = '50' WHERE CodPessoaCliente = @CodPessoaCliente;
