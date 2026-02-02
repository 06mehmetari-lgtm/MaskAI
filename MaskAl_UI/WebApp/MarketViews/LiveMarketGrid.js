// Market View Component
export const LiveMarketGrid = ({ symbol }) => {
    return {
        view: "RealTimeGrid",
        dataSource: "WebSocketHub",
        latencyMode: "UltraLow"
    };
};
