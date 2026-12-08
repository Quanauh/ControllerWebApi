SELECT transaction_id, id, account_number, counterpart_account_number, transaction_type,
       amount, balance_before, balance_after, transaction_date
FROM transactions
ORDER BY transaction_id ASC,
         CASE transaction_type WHEN 'TRANSFER_OUT' THEN 0 ELSE 1 END;
