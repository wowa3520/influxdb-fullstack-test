import { useEffect, useState } from 'react';
import Container from 'react-bootstrap/Container';
import Row from 'react-bootstrap/Row';
import Col from 'react-bootstrap/Col';
import Form from 'react-bootstrap/Form';
import Button from 'react-bootstrap/Button';
import Alert from 'react-bootstrap/Alert';
import DatePicker, { registerLocale } from 'react-datepicker';
import { ru } from 'date-fns/locale';
import moment from 'moment-timezone';
import SpeedChart from './components/SpeedChart';
import VoltageChart from './components/VoltageChart';
import FuelLevelsChart from './components/FuelLevelsChart';
import FuelTotalChart from './components/FuelTotalChart';
import TrackMap from './components/TrackMap';
import { useTimeZone } from './contexts/TimeZoneContext';
import './App.css';
import 'react-datepicker/dist/react-datepicker.css';

// Регистрируем русскую локаль для DatePicker
registerLocale('ru', ru);

function App() {
const { timeZone, isLoading: isLoadingTimeZone } = useTimeZone();
const [imeis, setImeis] = useState([]);
const [selectedImei, setSelectedImei] = useState('');
const [loading, setLoading] = useState(true);
const [speedData, setSpeedData] = useState([]);
const [voltageData, setVoltageData] = useState([]);
const [fuelLevelsData, setFuelLevelsData] = useState({});
    const [fuelTotalData, setFuelTotalData] = useState([]);
    const [trackData, setTrackData] = useState([]);
    const [loadingTelemetry, setLoadingTelemetry] = useState(false);
    const [aggregationInfo, setAggregationInfo] = useState(null);
    const [error, setError] = useState(null);
    
// Date range state - initialize with timezone when available
const [startDate, setStartDate] = useState(() => {
    return moment().subtract(1, 'days').toDate(); // Default to yesterday
});
const [endDate, setEndDate] = useState(() => {
    return moment().toDate(); // Default to today
});

// Helper function to convert date to timezone-aware moment and then to UTC ISO
const convertDateToUTCISO = (date) => {
    if (!date || !timeZone) return null;
    // Treat the selected date as being in the user's timezone
    return moment.tz(date, timeZone).utc().toISOString();
};

    const fetchImeis = async () => {
        try {
            setLoading(true);
            setError(null);
            const response = await fetch('/api/imeis');
            if (!response.ok) {
                const errorText = await response.text();
                throw new Error(`Не удалось загрузить список IMEI: ${response.status} ${response.statusText}${errorText ? ` - ${errorText}` : ''}`);
            }
            const data = await response.json();
            setImeis(data);
            setLoading(false);
        } catch (error) {
            console.error('Error fetching IMEIs:', error);
            setError(`Ошибка при загрузке списка IMEI: ${error.message}`);
            setLoading(false);
        }
    };

    useEffect(() => {
        fetchImeis();
    }, []);

    const fetchTelemetry = async () => {
        if (!selectedImei || !timeZone) {
            setSpeedData([]);
            setVoltageData([]);
            setFuelLevelsData({});
            setFuelTotalData([]);
            setTrackData([]);
            setAggregationInfo(null);
            return;
        }

        setLoadingTelemetry(true);
        setError(null);

        try {
            // Convert dates from local timezone to UTC ISO format
            const startIso = convertDateToUTCISO(startDate);
            const endIso = convertDateToUTCISO(endDate);
            
            if (!startIso || !endIso) {
                throw new Error('Некорректный диапазон дат');
            }

            const response = await fetch(`/api/v2/telemetry?imei=${selectedImei}&start=${startIso}&end=${endIso}`);
            if (!response.ok) {
                const errorText = await response.text();
                throw new Error(`Не удалось загрузить данные телеметрии: ${response.status} ${response.statusText}${errorText ? ` - ${errorText}` : ''}`);
            }
            const data = await response.json();
            setSpeedData(data.series.speed);
            setVoltageData(data.series.main_power_voltage);
            setFuelLevelsData(data.series.fls485_levels);
            setFuelTotalData(data.series.fls485_level_total);
            setTrackData(data.track);
            setAggregationInfo({
                window: data.aggregation_window,
                description: data.aggregation_description
            });
        } catch (error) {
            console.error('Error fetching telemetry:', error);
            setError(`Ошибка при загрузке данных телеметрии: ${error.message}`);
            setSpeedData([]);
            setVoltageData([]);
            setFuelLevelsData({});
            setFuelTotalData([]);
            setTrackData([]);
            setAggregationInfo(null);
        } finally {
            setLoadingTelemetry(false);
        }
    };

    // Update dates when timezone changes
    useEffect(() => {
        if (timeZone && !isLoadingTimeZone) {
            // Re-initialize dates with proper timezone
            setStartDate(moment.tz(timeZone).subtract(1, 'days').toDate());
            setEndDate(moment.tz(timeZone).toDate());
        }
    }, [timeZone, isLoadingTimeZone]);

    useEffect(() => {
        if (!isLoadingTimeZone) {
            fetchTelemetry();
        }
    }, [selectedImei, timeZone]); // Refetch when IMEI or timezone changes

    return (
        <Container className="mt-2 mb-4">
            <Row>
                <Col xs="12" lg="6"><h1>Монитор</h1></Col>
                <Col xs="12" lg="6" style={{ textAlign: 'right', display: 'flex', alignItems: 'center', justifyContent: 'flex-end' }}>
                    <div aria-live="polite" style={{ fontSize: '0.95rem' }}>
                        <span style={{ color: '#6c757d', marginRight: 6 }}>Часовой пояс:</span>
                        <strong>{timeZone || '—'}</strong>
                    </div>
                </Col>
            </Row>
            <hr />
            {isLoadingTimeZone && (
                <Row className="mb-3">
                    <Col xs="12">
                        <div className="text-center text-muted">
                            Загрузка настроек временной зоны...
                        </div>
                    </Col>
                </Row>
            )}
            {error && (
                <Row className="mb-3">
                    <Col xs="12">
                        <Alert variant="danger" dismissible onClose={() => setError(null)}>
                            <Alert.Heading>Ошибка загрузки данных</Alert.Heading>
                            <p>{error}</p>
                            <div className="d-flex gap-2">
                                <Button 
                                    variant="outline-danger" 
                                    size="sm" 
                                    onClick={() => {
                                        if (error.includes('IMEI')) {
                                            fetchImeis();
                                        } else if (selectedImei && timeZone) {
                                            fetchTelemetry();
                                        }
                                    }}
                                    disabled={loading || loadingTelemetry}
                                >
                                    {(loading || loadingTelemetry) ? 'Загрузка...' : 'Повторить попытку'}
                                </Button>
                            </div>
                        </Alert>
                    </Col>
                </Row>
            )}
            <Row>
                <Col xs="12" lg="4" className="mb-3">
                    <Form.Label>IMEI устройства</Form.Label>
                    <Form.Select
                        aria-label="Выберите IMEI"
                        value={selectedImei}
                        onChange={(e) => setSelectedImei(e.target.value)}
                        disabled={loading}
                    >
                        <option value="">
                            {loading ? 'Загрузка...' : 'Выберите IMEI'}
                        </option>
                        {imeis.map((imei) => (
                            <option key={imei} value={imei}>
                                {imei}
                            </option>
                        ))}
                    </Form.Select>
                </Col>
                <Col xs="6" lg="3" className="mb-3">
                    <Form.Label>
                        Дата начала
                    </Form.Label>
                    <div>
                        <DatePicker
                            selected={startDate}
                            onChange={(date) => setStartDate(date)}
                            showTimeSelect
                            dateFormat="dd/MM/yyyy HH:mm"
                            timeFormat="HH:mm"
                            timeIntervals={15}
                            className="form-control"
                            placeholderText="Выберите дату начала"
                            maxDate={endDate}
                            locale="ru"
                            disabled={isLoadingTimeZone || !timeZone}
                        />
                    </div>
                </Col>
                <Col xs="6" lg="3" className="mb-3">
                    <Form.Label>
                        Дата окончания
                    </Form.Label>
                    <div>
                        <DatePicker
                            selected={endDate}
                            onChange={(date) => setEndDate(date)}
                            showTimeSelect
                            dateFormat="dd/MM/yyyy HH:mm"
                            timeFormat="HH:mm"
                            timeIntervals={15}
                            className="form-control"
                            placeholderText="Выберите дату окончания"
                            minDate={startDate}
                            maxDate={timeZone ? moment.tz(timeZone).toDate() : new Date()}
                            locale="ru"
                            disabled={isLoadingTimeZone || !timeZone}
                        />
                    </div>
                </Col>
                <Col xs="12" lg="2" className="mb-3 d-flex align-items-end">
                    <Button 
                        variant="primary" 
                        onClick={fetchTelemetry}
                        disabled={!selectedImei || loadingTelemetry || isLoadingTimeZone || !timeZone}
                        className="w-100"
                    >
                        {loadingTelemetry ? 'Загрузка...' : 'Обновить'}
                    </Button>
                </Col>
            </Row>
            {selectedImei && startDate && endDate && timeZone && (
                <Row className="mb-2">
                    <Col xs="12">
                        <small className="text-muted">
                            Выбранный период: {moment.tz(startDate, timeZone).format('DD.MM.YYYY HH:mm')} - {moment.tz(endDate, timeZone).format('DD.MM.YYYY HH:mm')} ({timeZone})
                            <br />
                            UTC: {convertDateToUTCISO(startDate)} - {convertDateToUTCISO(endDate)}
                            {aggregationInfo && (
                                <>
                                    <br />
                                    <strong>Интервал агрегации:</strong> {aggregationInfo.description}
                                </>
                            )}
                        </small>
                    </Col>
                </Row>
            )}
            {selectedImei && (
                <>
                    <Row className="mt-4">
                        <Col xs="12">
                            <h3>Маршрут на карте</h3>
                            {loadingTelemetry ? (
                                <div style={{ textAlign: 'center', padding: '20px' }}>
                                    Загрузка данных...
                                </div>
                            ) : (
                                <TrackMap data={trackData} />
                            )}
                        </Col>
                    </Row>
                    <hr />
                    <Row>
                        <Col xs="12">
                            <h3>График скорости</h3>
                            {loadingTelemetry ? (
                                <div style={{ textAlign: 'center', padding: '20px' }}>
                                    Загрузка данных...
                                </div>
                            ) : (
                                <SpeedChart data={speedData} aggregationInfo={aggregationInfo} />
                            )}
                        </Col>
                    </Row>
                    <hr />
                    <Row>
                        <Col xs="12">
                            <h3>График основного напряжения питания</h3>
                            {loadingTelemetry ? (
                                <div style={{ textAlign: 'center', padding: '20px' }}>
                                    Загрузка данных...
                                </div>
                            ) : (
                                <VoltageChart data={voltageData} aggregationInfo={aggregationInfo} />
                            )}
                        </Col>
                    </Row>
                    <hr />
                    <Row>
                        <Col xs="12">
                            <h3>График уровня топлива (FLS485)</h3>
                            {loadingTelemetry ? (
                                <div style={{ textAlign: 'center', padding: '20px' }}>
                                    Загрузка данных...
                                </div>
                            ) : (
                                <FuelLevelsChart data={fuelLevelsData} aggregationInfo={aggregationInfo} />
                            )}
                        </Col>
                    </Row>
                    <hr />
                    <Row>
                        <Col xs="12">
                            <h3>График общего уровня топлива</h3>
                            {loadingTelemetry ? (
                                <div style={{ textAlign: 'center', padding: '20px' }}>
                                    Загрузка данных...
                                </div>
                            ) : (
                                <FuelTotalChart data={fuelTotalData} aggregationInfo={aggregationInfo} />
                            )}
                        </Col>
                    </Row>
                </>
            )}
        </Container>
    );
}

export default App;