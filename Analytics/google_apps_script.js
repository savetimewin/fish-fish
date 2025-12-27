
const SHEET_NAME = 'GameAnalytics';

function doPost(e) {
  try {

    if (!e || !e.postData || !e.postData.contents) {
      Logger.log('Error: No post data received');
      return ContentService.createTextOutput(JSON.stringify({
        success: false,
        error: 'No post data received'
      })).setMimeType(ContentService.MimeType.JSON);
    }

    let data;
    try {
      data = JSON.parse(e.postData.contents);
      Logger.log('Received data: ' + JSON.stringify(data));
    } catch (parseError) {
      Logger.log('JSON Parse Error: ' + parseError.toString());
      Logger.log('Raw data: ' + e.postData.contents);
      return ContentService.createTextOutput(JSON.stringify({
        success: false,
        error: 'JSON parse error: ' + parseError.toString()
      })).setMimeType(ContentService.MimeType.JSON);
    }

    let sheet;
    try {
      sheet = getOrCreateSheet();
    } catch (sheetError) {
      Logger.log('Sheet Error: ' + sheetError.toString());
      return ContentService.createTextOutput(JSON.stringify({
        success: false,
        error: 'Sheet error: ' + sheetError.toString()
      })).setMimeType(ContentService.MimeType.JSON);
    }

    if (sheet.getLastRow() === 0) {
      setHeaders(sheet);
    }

    try {
      const row = formatRowData(data);
      sheet.appendRow(row);
      Logger.log('Row added successfully');
    } catch (appendError) {
      Logger.log('Append Error: ' + appendError.toString());
      return ContentService.createTextOutput(JSON.stringify({
        success: false,
        error: 'Append error: ' + appendError.toString()
      })).setMimeType(ContentService.MimeType.JSON);
    }
    
    return ContentService.createTextOutput(JSON.stringify({
      success: true,
      message: 'Data added successfully'
    })).setMimeType(ContentService.MimeType.JSON);
    
  } catch (error) {

    Logger.log('General Error: ' + error.toString());
    Logger.log('Stack: ' + error.stack);

    return ContentService.createTextOutput(JSON.stringify({
      success: false,
      error: error.toString(),
      stack: error.stack
    })).setMimeType(ContentService.MimeType.JSON);
  }
}

function getOrCreateSheet() {
  const ss = SpreadsheetApp.getActiveSpreadsheet();
  let sheet = ss.getSheetByName(SHEET_NAME);
  
  if (!sheet) {
    sheet = ss.insertSheet(SHEET_NAME);
  }
  
  return sheet;
}

function setHeaders(sheet) {
  const headers = [
    'Timestamp',
    'Event Type',
    'Player ID',
    'Session ID',
    'Event Name',
    'Map Name',
    'Fish Name',
    'Coin Value',
    'Total Coins',
    'Stage',
    'Level',
    'Total Rooms',
    'Action',
    'Current Health',
    'Monster ID',
    'Portal Choice'
  ];
  
  sheet.getRange(1, 1, 1, headers.length).setValues([headers]);

  const headerRange = sheet.getRange(1, 1, 1, headers.length);
  headerRange.setFontWeight('bold');
  headerRange.setBackground('#4285f4');
  headerRange.setFontColor('#ffffff');

  sheet.autoResizeColumns(1, headers.length);
}

function formatRowData(data) {
  try {
    const additional = data.additionalData || {};

    const formatValue = (value) => {
      if (value === null || value === undefined) {
        return '';
      }

      if (value === 0 || value === '0') {
        return 0;
      }
      
      return value;
    };
    
    return [
      new Date(), 
      formatValue(data.eventType),
      formatValue(data.playerId),
      formatValue(data.sessionId),
      formatValue(data.eventName),
      formatValue(additional.mapName),
      formatValue(additional.fishName),
      formatValue(additional.coinValue),
      formatValue(additional.totalCoins),
      formatValue(additional.stage),
      formatValue(additional.level),
      formatValue(additional.totalRooms),
      formatValue(additional.action),
      formatValue(additional.currentHealth),
      formatValue(additional.monsterId),
      formatValue(additional.portalChoice)
    ];
  } catch (error) {
    Logger.log('formatRowData Error: ' + error.toString());
    throw error;
  }
}

function testDoPost() {
  const testData = {
    eventType: 'coin_collect',
    playerId: 'test_player_123',
    sessionId: 'test_session_456',
    eventName: 'collect',
    timestamp: new Date().toISOString(),
    additionalData: {
      coinValue: 5,
      totalCoins: 100
    }
  };
  
  const mockEvent = {
    postData: {
      contents: JSON.stringify(testData)
    }
  };
  
  const result = doPost(mockEvent);
  Logger.log('Test Result: ' + result.getContent());
}

function doGet(e) {
  return ContentService.createTextOutput(JSON.stringify({
    message: 'Google Sheets Analytics Web App is running',
    status: 'ready',
    instructions: 'Send POST requests from Unity with JSON data'
  })).setMimeType(ContentService.MimeType.JSON);
}

