import type { Feature, FileContent } from 'write-excel-file/browser';

export type WorkbookChart = {
  kind: 'bar' | 'horizontal-bar' | 'line' | 'area' | 'donut' | 'pie';
  title: string;
  hideValueAxis?: boolean;
  colorByCategory?: boolean;
  style: {
    background: string;
    border: string;
    text: string;
    muted: string;
    grid: string;
    colors: readonly string[];
  };
};

type WorksheetRows = readonly (readonly unknown[])[];

const chartNamespace = 'http://schemas.openxmlformats.org/drawingml/2006/chart';
const relationshipNamespace = 'http://schemas.openxmlformats.org/officeDocument/2006/relationships';
const chartPart = 'xl/charts/chart1.xml';
const xmlDeclaration = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>';
const categoryAxisId = 100;
const valueAxisId = 200;

function escapeXml(value: string) {
  return value
    .replace(/[\u0000-\u0008\u000B\u000C\u000E-\u001F\uFFFE\uFFFF]/g, '')
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;');
}

function solidFill(color: string, alpha?: number) {
  const hex = /^#([\da-f]{6})$/i.exec(color)?.[1];
  if (!hex) return '';
  const opacity = alpha === undefined ? '' : `<a:alpha val="${alpha}"/>`;
  return `<a:solidFill><a:srgbClr val="${hex.toUpperCase()}">${opacity}</a:srgbClr></a:solidFill>`;
}

function stroke(color: string, width: number) {
  return `<a:ln w="${width}">${solidFill(color)}</a:ln>`;
}

function textStyle(size: number, color: string, font: 'Georgia' | 'Arial') {
  return `<a:pPr><a:defRPr sz="${size}">${solidFill(color)}<a:latin typeface="${font}"/></a:defRPr></a:pPr>`;
}

function chartText(size: number, color: string) {
  return `<c:txPr><a:bodyPr/><a:lstStyle/><a:p>${textStyle(size, color, 'Arial')}</a:p></c:txPr>`;
}

function isWorksheetNumber(value: unknown): value is number {
  return typeof value === 'number' && Number.isFinite(value);
}

function lineMarkers(rows: WorksheetRows, column: number, color: string, background: string) {
  const marker = `<c:marker><c:symbol val="circle"/><c:size val="6"/>
    <c:spPr>${solidFill(background)}${stroke(color, 19050)}</c:spPr>
  </c:marker>`;
  if (rows.length <= 20) return marker;

  const isolated = rows.map((row, index) => {
    const show = isWorksheetNumber(row[column])
      && !isWorksheetNumber(rows[index - 1]?.[column])
      && !isWorksheetNumber(rows[index + 1]?.[column]);
    return show ? `<c:dPt><c:idx val="${index}"/>${marker}</c:dPt>` : '';
  });
  return `<c:marker><c:symbol val="none"/></c:marker>${isolated.join('')}`;
}

function chartSeriesStyle(
  kind: WorkbookChart['kind'], style: WorkbookChart['style'], index: number, rows: WorksheetRows, colorByCategory = false,
) {
  const { colors, background } = style;
  if (kind === 'donut' || kind === 'pie' || colorByCategory) {
    return colors.slice(0, rows.length).map((color, point) => `<c:dPt><c:idx val="${point}"/>
      <c:spPr>${solidFill(color)}${stroke(background, 19050)}</c:spPr>
    </c:dPt>`).join('');
  }
  const color = colors[index];
  if (!color) return '';
  switch (kind) {
    case 'line':
      return `<c:spPr>${stroke(color, 23813)}</c:spPr>${lineMarkers(rows, index + 1, color, background)}`;
    case 'area':
      return `<c:spPr>${solidFill(color, 16000)}<a:ln><a:noFill/></a:ln></c:spPr>`;
    default:
      return `<c:spPr>${solidFill(color)}<a:ln><a:noFill/></a:ln></c:spPr>`;
  }
}

function columnName(index: number) {
  let name = '';
  for (let column = index + 1; column > 0; column = Math.floor((column - 1) / 26)) {
    name = String.fromCharCode(65 + (column - 1) % 26) + name;
  }
  return name;
}

function stringReference(formula: string, values: readonly string[]) {
  return `<c:strRef><c:f>${formula}</c:f><c:strCache>
    <c:ptCount val="${values.length}"/>
    ${values.map((value, index) => `<c:pt idx="${index}"><c:v>${escapeXml(value)}</c:v></c:pt>`).join('')}
  </c:strCache></c:strRef>`;
}

function numberReference(formula: string, rows: WorksheetRows, column: number) {
  const points = rows.map((row, index) => {
    const value = row[column];
    return isWorksheetNumber(value)
      ? `<c:pt idx="${index}"><c:v>${value}</c:v></c:pt>`
      : '';
  });
  return `<c:numRef><c:f>${formula}</c:f><c:numCache>
    <c:formatCode>General</c:formatCode><c:ptCount val="${rows.length}"/>${points.join('')}
  </c:numCache></c:numRef>`;
}

function chartAxes({ kind, style, hideValueAxis }: WorkbookChart) {
  const horizontal = kind === 'horizontal-bar';
  return `<c:catAx>
    <c:axId val="${categoryAxisId}"/>
    <c:scaling><c:orientation val="${horizontal ? 'maxMin' : 'minMax'}"/></c:scaling>
    <c:delete val="0"/>
    <c:axPos val="${horizontal ? 'l' : 'b'}"/>
    <c:majorTickMark val="none"/><c:minorTickMark val="none"/>
    <c:tickLblPos val="low"/>
    ${chartText(900, style.muted)}
    <c:crossAx val="${valueAxisId}"/>
    <c:crosses val="autoZero"/>
    <c:auto val="1"/><c:lblAlgn val="ctr"/><c:lblOffset val="100"/>
  </c:catAx><c:valAx>
    <c:axId val="${valueAxisId}"/>
    <c:scaling><c:orientation val="minMax"/></c:scaling>
    <c:delete val="${hideValueAxis ? 1 : 0}"/>
    <c:axPos val="${horizontal ? 't' : 'l'}"/>
    <c:majorGridlines><c:spPr>${stroke(style.grid, 9525)}</c:spPr></c:majorGridlines>
    <c:majorTickMark val="none"/><c:minorTickMark val="none"/>
    <c:tickLblPos val="${horizontal ? 'high' : 'low'}"/>
    ${chartText(900, style.muted)}
    <c:crossAx val="${categoryAxisId}"/>
    <c:crosses val="autoZero"/>
    <c:crossBetween val="between"/>
  </c:valAx>`;
}

function chartPlot(chart: WorkbookChart, series: string, lineOverlay: string) {
  const { kind } = chart;
  const axisReferences = `<c:axId val="${categoryAxisId}"/><c:axId val="${valueAxisId}"/>`;
  const linePlot = (lineSeries: string) =>
    `<c:lineChart><c:grouping val="standard"/>${lineSeries}<c:marker val="1"/><c:smooth val="0"/>${axisReferences}</c:lineChart>`;
  switch (kind) {
    case 'donut':
      return `<c:doughnutChart><c:varyColors val="1"/>${series}<c:holeSize val="65"/></c:doughnutChart>`;
    case 'pie':
      return `<c:pieChart><c:varyColors val="1"/>${series}</c:pieChart>`;
    case 'line':
      return `${linePlot(series)}${chartAxes(chart)}`;
    case 'area':
      return `<c:areaChart><c:grouping val="standard"/>${series}${axisReferences}</c:areaChart>
        ${linePlot(lineOverlay)}${chartAxes(chart)}`;
    case 'bar':
    case 'horizontal-bar': {
      const horizontal = kind === 'horizontal-bar';
      return `<c:barChart><c:barDir val="${horizontal ? 'bar' : 'col'}"/>
        <c:grouping val="clustered"/>${series}${axisReferences}
      </c:barChart>${chartAxes(chart)}`;
    }
  }
}

function chartXml(sheet: string, columns: readonly string[], rows: WorksheetRows, chart: WorkbookChart) {
  const sheetReference = escapeXml(`'${sheet.replaceAll("'", "''")}'!`);
  const lastRow = rows.length + 1;
  const categories = stringReference(`${sheetReference}$A$2:$A$${lastRow}`, rows.map((row) => String(row[0] ?? '')));
  const radial = chart.kind === 'donut' || chart.kind === 'pie';
  const seriesColumns = columns.slice(1, radial ? 2 : undefined);
  const seriesValues = seriesColumns.map((label, index) => {
    const column = columnName(index + 1);
    const title = stringReference(`${sheetReference}$${column}$1`, [label]);
    const values = numberReference(`${sheetReference}$${column}$2:$${column}$${lastRow}`, rows, index + 1);
    return { title, values };
  });
  const renderSeries = (kind: WorkbookChart['kind'], offset = 0) => seriesValues.map(({ title, values }, index) => {
    const seriesIndex = index + offset;
    return `<c:ser><c:idx val="${seriesIndex}"/><c:order val="${seriesIndex}"/>
      <c:tx>${title}</c:tx>${chartSeriesStyle(kind, chart.style, index, rows, chart.colorByCategory)}
      <c:cat>${categories}</c:cat><c:val>${values}</c:val>${kind === 'line' ? '<c:smooth val="0"/>' : ''}
    </c:ser>`;
  }).join('');
  const series = renderSeries(chart.kind);
  // Excel area series do not support markers. The line series use the same worksheet cells.
  const lineOverlay = chart.kind === 'area' ? renderSeries('line', seriesValues.length) : '';
  const { style } = chart;
  const title = `<c:title><c:tx><c:rich><a:bodyPr/><a:lstStyle/><a:p>
      ${textStyle(1600, style.text, 'Georgia')}<a:r><a:t>${escapeXml(chart.title || 'График')}</a:t></a:r>
    </a:p></c:rich></c:tx><c:overlay val="0"/></c:title>`;
  const hiddenLegendEntries = chart.kind === 'area'
    ? seriesValues.map((_, index) => `<c:legendEntry><c:idx val="${index}"/><c:delete val="1"/></c:legendEntry>`).join('')
    : '';
  const legend = radial || chart.kind === 'area' || columns.length > 2
    ? `<c:legend><c:legendPos val="b"/>${hiddenLegendEntries}<c:overlay val="0"/>${chartText(1000, style.text)}</c:legend>`
    : '';

  return `${xmlDeclaration}<c:chartSpace xmlns:c="${chartNamespace}" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main">
    <c:roundedCorners val="1"/>
    <c:chart>${title}<c:plotArea><c:layout/>${chartPlot(chart, series, lineOverlay)}</c:plotArea>
      ${legend}<c:plotVisOnly val="1"/><c:dispBlanksAs val="gap"/>
    </c:chart>
    <c:spPr>${solidFill(style.background)}${stroke(style.border, 9525)}</c:spPr>
  </c:chartSpace>`;
}

function chartAnchor(firstColumn: number) {
  return `<xdr:twoCellAnchor>
    <xdr:from><xdr:col>${firstColumn}</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>0</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:from>
    <xdr:to><xdr:col>${firstColumn + 11}</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>21</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:to>
    <xdr:graphicFrame>
      <xdr:nvGraphicFramePr><xdr:cNvPr id="1" name="Chart 1"/><xdr:cNvGraphicFramePr/></xdr:nvGraphicFramePr>
      <xdr:xfrm><a:off x="0" y="0"/><a:ext cx="0" cy="0"/></xdr:xfrm>
      <a:graphic><a:graphicData uri="${chartNamespace}">
        <c:chart xmlns:c="${chartNamespace}" xmlns:r="${relationshipNamespace}" r:id="rId-chart"/>
      </a:graphicData></a:graphic>
    </xdr:graphicFrame>
    <xdr:clientData/>
  </xdr:twoCellAnchor>`;
}

export function createChartFeature(
  sheet: string,
  columns: readonly string[],
  rows: WorksheetRows,
  chart: WorkbookChart,
): Feature<FileContent | string> {
  return {
    files: {
      transform: {
        '[Content_Types].xml': {
          insert: () => `<Override PartName="/${chartPart}" ContentType="application/vnd.openxmlformats-officedocument.drawingml.chart+xml"/>`,
        },
        'xl/drawings/drawing{id}.xml': {
          insert: () => chartAnchor(columns.length + 1),
        },
        'xl/drawings/_rels/drawing{id}.xml.rels': {
          insert: () => `<Relationship Id="rId-chart" Type="${relationshipNamespace}/chart" Target="../charts/chart1.xml"/>`,
        },
      },
      write: {
        files: () => ({ [chartPart]: chartXml(sheet, columns, rows, chart) }),
      },
    },
  };
}
