-- PRO_ATENDIMENTO_GET e PRO_ATENDIMENTO_ABERTO_GET do PegadaMV (SomenteAberto = 1). O atendimento de grupo
-- ('G') tem uma linha por cliente em TBT_ATENDIMENTO_CLIENTE: o MIN devolve o primeiro como referencia.
SELECT A.CodAtendimento,
       CASE WHEN A.TipoClienteAtendimento = 'G' THEN RTRIM(A.Descricao)
            ELSE AC.CodPessoaCliente || ' - ' || RTRIM(A.Descricao) END AS Descricao,
       A.IndAberto,
       A.TipoClienteAtendimento,
       A.CodTabelaPreco,
       MIN(AC.CodPessoaCliente) AS CodPessoaCliente
FROM TBT_ATENDIMENTO A
INNER JOIN TBT_ATENDIMENTO_CLIENTE AC ON AC.CodAtendimento = A.CodAtendimento
WHERE A.CodUsuario = @CodUsuario
  AND A.CodMarca = @CodMarca
  AND IFNULL(A.IndFechado, 0) = 0
  AND (@CodAtendimento = '-1' OR A.CodAtendimento = @CodAtendimento)
  AND (@CodPessoaCliente = '-1' OR AC.CodPessoaCliente = @CodPessoaCliente)
  AND (@SomenteAberto = 0 OR A.IndAberto = 1)
GROUP BY A.CodAtendimento;
