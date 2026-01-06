import 'package:flutter/material.dart';

void main() {
  runApp(const ConverterApp());
}

class ConverterApp extends StatelessWidget {
  const ConverterApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Universal Converter',
      debugShowCheckedModeBanner: false,
      theme: ThemeData(
        colorScheme: ColorScheme.fromSeed(seedColor: Colors.teal),
        useMaterial3: true,
        inputDecorationTheme: const InputDecorationTheme(
          border: OutlineInputBorder(),
          prefixIconColor: Colors.teal,
        ),
      ),
      home: const ConverterHome(),
    );
  }
}

enum MeasurementType { distance, weight, temperature }

enum UnitSystem { metric, imperial }

class Unit {
  const Unit({
    required this.label,
    required this.symbol,
    required this.type,
    required this.system,
    this.factorToBase,
  });

  final String label;
  final String symbol;
  final MeasurementType type;
  final UnitSystem system;
  final double? factorToBase; // Null for temperature where formulas are used.

  String get fullLabel => '$label ($symbol)';
}

const List<Unit> units = [
  Unit(
    label: 'Kilometers',
    symbol: 'km',
    type: MeasurementType.distance,
    system: UnitSystem.metric,
    factorToBase: 1000,
  ),
  Unit(
    label: 'Meters',
    symbol: 'm',
    type: MeasurementType.distance,
    system: UnitSystem.metric,
    factorToBase: 1,
  ),
  Unit(
    label: 'Miles',
    symbol: 'mi',
    type: MeasurementType.distance,
    system: UnitSystem.imperial,
    factorToBase: 1609.34,
  ),
  Unit(
    label: 'Feet',
    symbol: 'ft',
    type: MeasurementType.distance,
    system: UnitSystem.imperial,
    factorToBase: 0.3048,
  ),
  Unit(
    label: 'Kilograms',
    symbol: 'kg',
    type: MeasurementType.weight,
    system: UnitSystem.metric,
    factorToBase: 1,
  ),
  Unit(
    label: 'Grams',
    symbol: 'g',
    type: MeasurementType.weight,
    system: UnitSystem.metric,
    factorToBase: 0.001,
  ),
  Unit(
    label: 'Pounds',
    symbol: 'lb',
    type: MeasurementType.weight,
    system: UnitSystem.imperial,
    factorToBase: 0.453592,
  ),
  Unit(
    label: 'Ounces',
    symbol: 'oz',
    type: MeasurementType.weight,
    system: UnitSystem.imperial,
    factorToBase: 0.0283495,
  ),
  Unit(
    label: 'Celsius',
    symbol: '°C',
    type: MeasurementType.temperature,
    system: UnitSystem.metric,
  ),
  Unit(
    label: 'Fahrenheit',
    symbol: '°F',
    type: MeasurementType.temperature,
    system: UnitSystem.imperial,
  ),
];

class ConverterHome extends StatefulWidget {
  const ConverterHome({super.key});

  @override
  State<ConverterHome> createState() => _ConverterHomeState();
}

class _ConverterHomeState extends State<ConverterHome> {
  final TextEditingController _inputController = TextEditingController();
  MeasurementType _selectedType = MeasurementType.distance;
  late Unit _fromUnit = _defaultsForType(_selectedType).$1;
  late Unit _toUnit = _defaultsForType(_selectedType).$2;
  String? _result;

  @override
  void dispose() {
    _inputController.dispose();
    super.dispose();
  }

  Iterable<Unit> _unitsForType(MeasurementType type) =>
      units.where((unit) => unit.type == type);

  (Unit, Unit) _defaultsForType(MeasurementType type) {
    final filtered = _unitsForType(type).toList();
    final metric = filtered.firstWhere((u) => u.system == UnitSystem.metric);
    final imperial = filtered.firstWhere((u) => u.system == UnitSystem.imperial);
    return (metric, imperial);
  }

  void _onTypeChanged(MeasurementType? newType) {
    if (newType == null) return;
    final defaults = _defaultsForType(newType);
    setState(() {
      _selectedType = newType;
      _fromUnit = defaults.$1;
      _toUnit = defaults.$2;
      _result = null;
      _inputController.clear();
    });
  }

  void _swapUnits() {
    setState(() {
      final temp = _fromUnit;
      _fromUnit = _toUnit;
      _toUnit = temp;
      _result = null;
    });
  }

  void _convert() {
    final input = double.tryParse(_inputController.text);
    if (input == null) {
      setState(() => _result = 'Please enter a valid number.');
      return;
    }
    if (_fromUnit.type != _toUnit.type) {
      setState(() => _result = 'Select units from the same measurement type.');
      return;
    }

    final value = _convertValue(input, _fromUnit, _toUnit);
    setState(() => _result = _formatResult(value, _toUnit));
  }

  double _convertValue(double value, Unit from, Unit to) {
    if (from.type == MeasurementType.temperature) {
      if (from == to) return value;
      if (from.label == 'Celsius') {
        return (value * 9 / 5) + 32;
      }
      return (value - 32) * 5 / 9;
    }

    final fromFactor = from.factorToBase!;
    final toFactor = to.factorToBase!;
    final baseValue = value * fromFactor;
    return baseValue / toFactor;
  }

  String _formatResult(double value, Unit unit) {
    final formatted = value.abs() < 0.01 ? value.toStringAsExponential(2) : value.toStringAsFixed(2);
    return '$formatted ${unit.symbol}';
  }

  @override
  Widget build(BuildContext context) {
    final typeOptions = MeasurementType.values
        .map((type) => DropdownMenuItem(
              value: type,
              child: Text(type.name[0].toUpperCase() + type.name.substring(1)),
            ))
        .toList();

    final unitOptions = _unitsForType(_selectedType)
        .map((unit) => DropdownMenuItem(
              value: unit,
              child: Text('${unit.fullLabel} • ${unit.system.name}'),
            ))
        .toList();

    return Scaffold(
      appBar: AppBar(
        title: const Text('Universal Converter'),
        centerTitle: true,
      ),
      body: LayoutBuilder(
        builder: (context, constraints) {
          final isWide = constraints.maxWidth > 640;
          return SingleChildScrollView(
            padding: const EdgeInsets.all(20),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                const Text(
                  'Convert between metric and imperial units for distance, weight, and temperature.',
                  style: TextStyle(fontSize: 16, height: 1.4),
                ),
                const SizedBox(height: 16),
                DropdownButtonFormField<MeasurementType>(
                  initialValue: _selectedType,
                  decoration: const InputDecoration(
                    labelText: 'Measurement type',
                    prefixIcon: Icon(Icons.straighten),
                  ),
                  items: typeOptions,
                  onChanged: _onTypeChanged,
                ),
                const SizedBox(height: 12),
                Flex(
                  direction: isWide ? Axis.horizontal : Axis.vertical,
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Expanded(
                      child: DropdownButtonFormField<Unit>(
                        initialValue: _fromUnit,
                        decoration: const InputDecoration(
                          labelText: 'From',
                          prefixIcon: Icon(Icons.call_made),
                        ),
                        items: unitOptions,
                        onChanged: (value) {
                          if (value != null) {
                            setState(() => _fromUnit = value);
                          }
                        },
                      ),
                    ),
                    Padding(
                      padding: EdgeInsets.symmetric(horizontal: isWide ? 12 : 0, vertical: isWide ? 0 : 8),
                      child: IconButton.filledTonal(
                        icon: const Icon(Icons.swap_horiz),
                        tooltip: 'Swap units',
                        onPressed: _swapUnits,
                      ),
                    ),
                    Expanded(
                      child: DropdownButtonFormField<Unit>(
                        initialValue: _toUnit,
                        decoration: const InputDecoration(
                          labelText: 'To',
                          prefixIcon: Icon(Icons.call_received),
                        ),
                        items: unitOptions,
                        onChanged: (value) {
                          if (value != null) {
                            setState(() => _toUnit = value);
                          }
                        },
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 12),
                TextField(
                  controller: _inputController,
                  keyboardType: const TextInputType.numberWithOptions(decimal: true, signed: false),
                  decoration: InputDecoration(
                    labelText: 'Value in ${_fromUnit.symbol}',
                    prefixIcon: const Icon(Icons.numbers),
                    suffixIcon: IconButton(
                      icon: const Icon(Icons.clear),
                      onPressed: () {
                        _inputController.clear();
                        setState(() => _result = null);
                      },
                    ),
                  ),
                  onSubmitted: (_) => _convert(),
                ),
                const SizedBox(height: 16),
                Row(
                  children: [
                    Expanded(
                      child: FilledButton.icon(
                        onPressed: _convert,
                        icon: const Icon(Icons.calculate),
                        label: const Text('Convert'),
                      ),
                    ),
                    const SizedBox(width: 12),
                    OutlinedButton.icon(
                      onPressed: () {
                        _inputController.clear();
                        setState(() => _result = null);
                      },
                      icon: const Icon(Icons.refresh),
                      label: const Text('Reset'),
                    ),
                  ],
                ),
                const SizedBox(height: 20),
                Card(
                  elevation: 0,
                  color: Theme.of(context).colorScheme.surfaceContainerHighest,
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          'Result',
                          style: Theme.of(context).textTheme.titleMedium,
                        ),
                        const SizedBox(height: 8),
                        AnimatedSize(
                          duration: const Duration(milliseconds: 250),
                          curve: Curves.easeInOut,
                          child: _result == null
                              ? const Text('Enter a value and tap Convert.')
                              : Text(
                                  _result!,
                                  style: Theme.of(context).textTheme.headlineSmall?.copyWith(
                                        color: Theme.of(context).colorScheme.primary,
                                        fontWeight: FontWeight.bold,
                                      ),
                                ),
                        ),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 12),
                Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  children: [
                    _PresetChip(
                      label: '1 mile → km',
                      onSelected: () {
                        setState(() {
                          _selectedType = MeasurementType.distance;
                          _fromUnit = units.firstWhere((u) => u.label == 'Miles');
                          _toUnit = units.firstWhere((u) => u.label == 'Kilometers');
                          _inputController.text = '1';
                        });
                        _convert();
                      },
                    ),
                    _PresetChip(
                      label: '5 kg → lb',
                      onSelected: () {
                        setState(() {
                          _selectedType = MeasurementType.weight;
                          _fromUnit = units.firstWhere((u) => u.label == 'Kilograms');
                          _toUnit = units.firstWhere((u) => u.label == 'Pounds');
                          _inputController.text = '5';
                        });
                        _convert();
                      },
                    ),
                    _PresetChip(
                      label: '72°F → °C',
                      onSelected: () {
                        setState(() {
                          _selectedType = MeasurementType.temperature;
                          _fromUnit = units.firstWhere((u) => u.label == 'Fahrenheit');
                          _toUnit = units.firstWhere((u) => u.label == 'Celsius');
                          _inputController.text = '72';
                        });
                        _convert();
                      },
                    ),
                  ],
                ),
              ],
            ),
          );
        },
      ),
    );
  }
}

class _PresetChip extends StatelessWidget {
  const _PresetChip({required this.label, required this.onSelected});

  final String label;
  final VoidCallback onSelected;

  @override
  Widget build(BuildContext context) {
    return FilterChip(
      label: Text(label),
      selected: false,
      onSelected: (_) => onSelected(),
    );
  }
}
