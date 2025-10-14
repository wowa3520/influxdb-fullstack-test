import { createContext, useContext, useState, useEffect } from 'react';

const TimeZoneContext = createContext();

export const useTimeZone = () => {
    const context = useContext(TimeZoneContext);
    if (!context) {
        throw new Error('useTimeZone must be used within TimeZoneProvider');
    }
    return context;
};

export const TimeZoneProvider = ({ children }) => {
    const [timeZone, setTimeZone] = useState('UTC');
    const [isLoading, setIsLoading] = useState(true);

    useEffect(() => {
        const fetchTimeZone = async () => {
            try {
                const response = await fetch('/api/timezone');
                if (response.ok) {
                    const data = await response.json();
                    if (data.timeZone) {
                        setTimeZone(data.timeZone);
                    }
                }
            } catch (error) {
                console.error('Error fetching timezone:', error);
            } finally {
                setIsLoading(false);
            }
        };

        fetchTimeZone();
    }, []);

    return (
        <TimeZoneContext.Provider value={{ timeZone, isLoading }}>
            {children}
        </TimeZoneContext.Provider>
    );
};
