-- PRO_PRAZO_ADICIONAL_GET do PegadaMV.
SELECT
   DiasPrazoAdicional,
   CodTipoPedido,
   Percentual,
   IndAtivo,
   AbatimentoComissao,
   IncidenciaRepresentante,
   IncidenciaCliente,
   IncidenciaGrupo
 FROM TBT_PRAZO_ADICIONAL
   WHERE CodTipoPedido = @CodTipoPedido
   AND DiasPrazoAdicional = @DiasPrazoAdicional
   AND IndAtivo = 1;
