       IDENTIFICATION DIVISION.
       PROGRAM-ID. SALESRPT.
      *****************************************************************
      * SALES REPORT                                                  *
      * READS SALES SORTED BY REGION AND PRINTS A TOTAL FOR EACH ONE. *
      *****************************************************************
       ENVIRONMENT DIVISION.
       INPUT-OUTPUT SECTION.
       FILE-CONTROL.
           SELECT SALES-FILE   ASSIGN TO SALESIN
                               FILE STATUS IS WS-SALES-STATUS.
           SELECT PRINT-FILE   ASSIGN TO SALESOUT
                               FILE STATUS IS WS-PRINT-STATUS.

       DATA DIVISION.
       FILE SECTION.
       FD  SALES-FILE
           RECORDING MODE IS F.
       01  SALES-RECORD.
           05  SR-REGION             PIC X(10).
           05  SR-ITEM               PIC X(20).
           05  SR-QUANTITY           PIC 9(05).
           05  SR-PRICE              PIC 9(05)V99.
           05  FILLER                PIC X(38).

       FD  PRINT-FILE
           RECORDING MODE IS F.
       01  PRINT-RECORD              PIC X(80).

       WORKING-STORAGE SECTION.
       01  WS-SALES-STATUS           PIC X(02) VALUE SPACES.
       01  WS-PRINT-STATUS           PIC X(02) VALUE SPACES.
       01  WS-END-OF-FILE            PIC X(01) VALUE 'N'.
           88  END-OF-FILE                     VALUE 'Y'.
       01  WS-LAST-REGION            PIC X(10) VALUE SPACES.
       01  WS-AMOUNT                 PIC 9(09)V99 COMP-3 VALUE ZERO.
       01  WS-REGION-TOTAL           PIC 9(09)V99 COMP-3 VALUE ZERO.
       01  WS-GRAND-TOTAL            PIC 9(09)V99 COMP-3 VALUE ZERO.

       01  WS-HEADING.
           05  FILLER                PIC X(12) VALUE 'REGION'.
           05  FILLER                PIC X(22) VALUE 'ITEM'.
           05  FILLER                PIC X(08) VALUE 'QUANTITY'.
           05  FILLER                PIC X(16) VALUE
               '          AMOUNT'.
       01  WS-DETAIL.
           05  DL-REGION             PIC X(12).
           05  DL-ITEM               PIC X(22).
           05  DL-QUANTITY           PIC ZZ,ZZ9.
           05  FILLER                PIC X(04) VALUE SPACES.
           05  DL-AMOUNT             PIC ZZZ,ZZZ,ZZ9.99.
       01  WS-TOTAL-LINE.
           05  TL-TEXT               PIC X(12).
           05  TL-REGION             PIC X(32).
           05  TL-AMOUNT             PIC ZZZ,ZZZ,ZZ9.99.

       PROCEDURE DIVISION.
       0000-MAIN.
           PERFORM 1000-OPEN-FILES
           PERFORM 2000-READ-SALES
           PERFORM 3000-PROCESS-SALE UNTIL END-OF-FILE
           PERFORM 4000-FINISH
           GOBACK.

       1000-OPEN-FILES.
           OPEN INPUT  SALES-FILE
           IF WS-SALES-STATUS NOT = '00'
               DISPLAY 'CANNOT OPEN SALESIN, STATUS ' WS-SALES-STATUS
               MOVE 16 TO RETURN-CODE
               GOBACK
           END-IF
           OPEN OUTPUT PRINT-FILE
           IF WS-PRINT-STATUS NOT = '00'
               DISPLAY 'CANNOT OPEN SALESOUT, STATUS ' WS-PRINT-STATUS
               MOVE 16 TO RETURN-CODE
               GOBACK
           END-IF
           WRITE PRINT-RECORD FROM WS-HEADING.

       2000-READ-SALES.
           READ SALES-FILE
               AT END MOVE 'Y' TO WS-END-OF-FILE
           END-READ.

       3000-PROCESS-SALE.
           IF SR-REGION NOT = WS-LAST-REGION
               PERFORM 3500-REGION-TOTAL
               MOVE SR-REGION TO WS-LAST-REGION
           END-IF
           COMPUTE WS-AMOUNT = SR-QUANTITY * SR-PRICE
           ADD WS-AMOUNT TO WS-REGION-TOTAL
           ADD WS-AMOUNT TO WS-GRAND-TOTAL
           MOVE SR-REGION   TO DL-REGION
           MOVE SR-ITEM     TO DL-ITEM
           MOVE SR-QUANTITY TO DL-QUANTITY
           MOVE WS-AMOUNT   TO DL-AMOUNT
           WRITE PRINT-RECORD FROM WS-DETAIL
      *    DISPLAY 'DEBUG: ITEM   ' SR-ITEM
      *    DISPLAY 'DEBUG: AMOUNT ' DL-AMOUNT
           PERFORM 2000-READ-SALES.

       3500-REGION-TOTAL.
           IF WS-LAST-REGION NOT = SPACES
               MOVE 'TOTAL'         TO TL-TEXT
               MOVE WS-LAST-REGION  TO TL-REGION
               MOVE WS-REGION-TOTAL TO TL-AMOUNT
               WRITE PRINT-RECORD FROM WS-TOTAL-LINE
               MOVE ZERO TO WS-REGION-TOTAL
           END-IF.

       4000-FINISH.
           PERFORM 3500-REGION-TOTAL
           MOVE 'GRAND TOTAL'  TO TL-TEXT
           MOVE SPACES         TO TL-REGION
           MOVE WS-GRAND-TOTAL TO TL-AMOUNT
           WRITE PRINT-RECORD FROM WS-TOTAL-LINE
           CLOSE SALES-FILE PRINT-FILE.
