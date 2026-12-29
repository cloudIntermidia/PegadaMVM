-- contatoBoleto (PegadaIOS): telefone do contato que recebe copia; vazio se faltar o telefone e nulo se faltar o contato.
SELECT IFNULL(TRIM(C.Telefone), '')
FROM TBT_CONTATO C
INNER JOIN TBT_CLIENTE CLI ON CLI.CodPessoaCliente = C.CodPessoaCliente
WHERE C.CodPessoaCliente = @CodPessoaCliente
  AND (C.CopiaBoleto = 1 OR C.CopiaPedido = 1)
  AND CLI.Email IS NOT NULL
  AND IFNULL(C.IndExcluido, 0) = 0
LIMIT 1;
