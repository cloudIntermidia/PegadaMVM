-- Cadastro em digitacao que ficou sem endereco esta incompleto e o servidor recusaria.
DELETE FROM TBT_CLIENTE
WHERE CodSituacaoCliente = '50'
  AND NOT EXISTS (SELECT 1 FROM TBT_ENDERECO_CLIENTE E WHERE E.CodPessoaCliente = TBT_CLIENTE.CodPessoaCliente);
