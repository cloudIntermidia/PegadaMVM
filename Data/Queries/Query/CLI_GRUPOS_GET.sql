-- gruposForUsuario do PegadaIOS: grupos (redes) da carteira, com quantos clientes e quantos bloqueados.
SELECT GC.CodGrupoCliente,
       GC.Descricao,
       COUNT(*) AS QtdClientes,
       SUM(CASE WHEN C.IndAtivo = 1
                 AND SC.IDExterno = 1
                 AND C.CreditoLiberado = 1
                 AND (C.UsaClasseRisco = 0 OR (C.UsaClasseRisco = 1 AND CR.PermiteDigitacao))
                THEN 0 ELSE 1 END) AS QtdBloqueados
FROM TBT_GRUPO_CLIENTE GC
INNER JOIN TBT_CLIENTE C ON C.CodGrupoCliente = GC.CodGrupoCliente
INNER JOIN TBT_SITUACAO_CLIENTE SC ON SC.CodSituacaoCliente = C.CodSituacaoCliente
INNER JOIN TBT_CLASSE_RISCO CR ON CR.CodClasseRisco = C.CodClasseRisco
WHERE EXISTS (
	SELECT 1
	FROM TBT_MARCA_CLIENTE MC
	WHERE MC.CodPessoaCliente = C.CodPessoaCliente
	  AND ((@CodTipoPessoa = '3' AND MC.CodPessoaVendedor = @CodPessoa) OR MC.CodPessoaRepresentante = @CodPessoa)
)
GROUP BY GC.CodGrupoCliente
ORDER BY GC.Descricao;
