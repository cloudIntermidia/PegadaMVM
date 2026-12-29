-- Atendimento ja existente do usuario para o grupo (rede), reaproveitado ao abrir o mesmo grupo de novo.
SELECT A.CodAtendimento
FROM TBT_ATENDIMENTO A
INNER JOIN TBT_ATENDIMENTO_CLIENTE AC ON AC.CodAtendimento = A.CodAtendimento
INNER JOIN TBT_CLIENTE C ON C.CodPessoaCliente = AC.CodPessoaCliente
WHERE A.TipoClienteAtendimento = 'G'
  AND A.CodUsuario = @CodUsuario
  AND A.CodMarca = @CodMarca
  AND IFNULL(A.IndFechado, 0) = 0
  AND C.CodGrupoCliente = @CodGrupoCliente
ORDER BY A.CodAtendimento DESC
LIMIT 1;
