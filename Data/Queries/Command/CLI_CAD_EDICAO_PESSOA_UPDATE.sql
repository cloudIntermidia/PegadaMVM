-- O codigo com ponto e de cliente ainda nao integrado: apontar CodPessoaAFV para ele mesmo o tiraria da lista.
UPDATE TBT_PESSOA
SET Email = @EmailNFE, CodPessoaAFV = CASE WHEN CodPessoa LIKE '%.%' THEN CodPessoaAFV ELSE CodPessoa END
WHERE CodPessoa = @CodPessoaCliente;
