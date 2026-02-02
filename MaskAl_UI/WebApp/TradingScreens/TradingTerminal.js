// Trader Dashboard Core Component
export const TradingTerminal = () => {
  return {
    views: ['LiveChart', 'OrderEntry', 'PositionList'],
    security: 'JWT_Required',
    streaming: 'WS_Enabled'
  };
};
