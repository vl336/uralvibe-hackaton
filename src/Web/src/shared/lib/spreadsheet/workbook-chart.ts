import type { Feature, FileContent } from 'write-excel-file/browser';

export type WorkbookChart = {
  kind: 'bar' | 'horizontal-bar' | 'line' | 'area' | 'donut';
  title: string;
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
    return typeof value === 'number' && Number.isFinite(value)
      ? `<c:pt idx="${index}"><c:v>${value}</c:v></c:pt>`
      : '';
  });
  return `<c:numRef><c:f>${formula}</c:f><c:numCache>
    <c:formatCode>General</c:formatCode><c:ptCount val="${rows.length}"/>${points.join('')}
  </c:numCache></c:numRef>`;
}

function chartAxes(horizontal: boolean) {
  return `<c:catAx>
    <c:axId val="${categoryAxisId}"/>
    <c:scaling><c:orientation val="minMax"/></c:scaling>
    <c:axPos val="${horizontal ? 'l' : 'b'}"/>
    <c:tickLblPos val="nextTo"/>
    <c:crossAx val="${valueAxisId}"/>
    <c:crosses val="autoZero"/>
    <c:auto val="1"/><c:lblAlgn val="ctr"/><c:lblOffset val="100"/>
  </c:catAx><c:valAx>
    <c:axId val="${valueAxisId}"/>
    <c:scaling><c:orientation val="minMax"/></c:scaling>
    <c:axPos val="${horizontal ? 'b' : 'l'}"/>
    <c:majorGridlines/>
    <c:tickLblPos val="nextTo"/>
    <c:crossAx val="${categoryAxisId}"/>
    <c:crosses val="autoZero"/>
    <c:crossBetween val="between"/>
  </c:valAx>`;
}

function chartPlot(kind: WorkbookChart['kind'], series: string) {
  const axisReferences = `<c:axId val="${categoryAxisId}"/><c:axId val="${valueAxisId}"/>`;
  switch (kind) {
    case 'donut':
      return `<c:doughnutChart><c:varyColors val="1"/>${series}<c:holeSize val="65"/></c:doughnutChart>`;
    case 'line':
      return `<c:lineChart><c:grouping val="standard"/>${series}<c:marker val="0"/>${axisReferences}</c:lineChart>${chartAxes(false)}`;
    case 'area':
      return `<c:areaChart><c:grouping val="standard"/>${series}${axisReferences}</c:areaChart>${chartAxes(false)}`;
    case 'bar':
    case 'horizontal-bar': {
      const horizontal = kind === 'horizontal-bar';
      return `<c:barChart><c:barDir val="${horizontal ? 'bar' : 'col'}"/>
        <c:grouping val="clustered"/>${series}${axisReferences}
      </c:barChart>${chartAxes(horizontal)}`;
    }
  }
}

function chartXml(sheet: string, columns: readonly string[], rows: WorksheetRows, chart: WorkbookChart) {
  const sheetReference = escapeXml(`'${sheet.replaceAll("'", "''")}'!`);
  const lastRow = rows.length + 1;
  const categories = stringReference(`${sheetReference}$A$2:$A$${lastRow}`, rows.map((row) => String(row[0] ?? '')));
  const seriesColumns = columns.slice(1, chart.kind === 'donut' ? 2 : undefined);
  const series = seriesColumns.map((label, index) => {
    const column = columnName(index + 1);
    const title = stringReference(`${sheetReference}$${column}$1`, [label]);
    const values = numberReference(`${sheetReference}$${column}$2:$${column}$${lastRow}`, rows, index + 1);
    const marker = chart.kind === 'line' ? '<c:marker><c:symbol val="none"/></c:marker>' : '';
    return `<c:ser><c:idx val="${index}"/><c:order val="${index}"/>
      <c:tx>${title}</c:tx>${marker}<c:cat>${categories}</c:cat><c:val>${values}</c:val>
    </c:ser>`;
  }).join('');
  const title = `<c:title><c:tx><c:rich><a:bodyPr/><a:lstStyle/><a:p><a:r>
      <a:t>${escapeXml(chart.title || 'График')}</a:t>
    </a:r></a:p></c:rich></c:tx></c:title>`;
  const legend = chart.kind === 'donut' || columns.length > 2
    ? '<c:legend><c:legendPos val="b"/></c:legend>'
    : '';

  return `${xmlDeclaration}<c:chartSpace xmlns:c="${chartNamespace}" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main">
    <c:chart>${title}<c:plotArea><c:layout/>${chartPlot(chart.kind, series)}</c:plotArea>
      ${legend}<c:plotVisOnly val="1"/><c:dispBlanksAs val="gap"/>
    </c:chart>
  </c:chartSpace>`;
}

function chartAnchor(firstColumn: number) {
  return `<xdr:twoCellAnchor>
    <xdr:from><xdr:col>${firstColumn}</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>0</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:from>
    <xdr:to><xdr:col>${firstColumn + 10}</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>19</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:to>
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
